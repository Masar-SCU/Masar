using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;

namespace Masar.Application.Auth.Common;

/// <summary>
/// Re-checks a signed-in user's current password, allowing 5 wrong attempts
/// per 15 minutes across every endpoint that asks for it, so a stolen access
/// token cannot be used to guess the password. Lives here rather than in the
/// HTTP rate limiter because only wrong passwords count: correct ones and
/// invalid forms must not lock anyone out. Singleton; state is per instance.
/// </summary>
public sealed class PasswordConfirmationGuard(IPasswordHasher passwordHasher, TimeProvider clock)
{
    public const int MaxFailures = 5;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, Attempts> _attempts = [];

    /// <exception cref="RateLimitedException">Too many wrong attempts; the password was not checked.</exception>
    public bool Verify(User user, string password)
    {
        // Counted before the slow hash check and given back on success, so
        // parallel requests cannot all slip in under the limit.
        var attempts = Reserve(user.Id);
        var correct = passwordHasher.Verify(password, user.PasswordHash);
        if (correct)
        {
            lock (_lock) attempts.Count--;
        }

        return correct;
    }

    private Attempts Reserve(Guid userId)
    {
        lock (_lock)
        {
            var now = clock.GetUtcNow();
            if (!_attempts.TryGetValue(userId, out var attempts) || attempts.ResetsAt <= now)
            {
                foreach (var expired in _attempts.Where(a => a.Value.ResetsAt <= now).Select(a => a.Key).ToList())
                {
                    _attempts.Remove(expired);
                }

                _attempts[userId] = attempts = new Attempts { ResetsAt = now + Window };
            }

            if (attempts.Count >= MaxFailures)
            {
                throw new RateLimitedException(attempts.ResetsAt - now);
            }

            attempts.Count++;
            return attempts;
        }
    }

    private sealed class Attempts
    {
        public int Count { get; set; }
        public required DateTimeOffset ResetsAt { get; init; }
    }
}
