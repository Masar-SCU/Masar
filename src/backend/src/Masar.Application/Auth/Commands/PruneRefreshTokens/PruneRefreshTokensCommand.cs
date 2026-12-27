using Masar.Application.Common.Interfaces;
using MediatR;

namespace Masar.Application.Auth.Commands.PruneRefreshTokens;

/// <summary>
/// Deletes expired refresh tokens. Revoked tokens are kept until they expire
/// too, because replaying one is how a stolen session is detected. Run on a
/// schedule, never from an HTTP request.
/// </summary>
public record PruneRefreshTokensCommand : IRequest<int>;

public class PruneRefreshTokensCommandHandler : IRequestHandler<PruneRefreshTokensCommand, int>
{
    /// <summary>Keeps each delete short, so a large backlog never holds locks for long.</summary>
    public const int BatchSize = 1000;

    private readonly IUserRepository _users;
    private readonly TimeProvider _clock;

    public PruneRefreshTokensCommandHandler(IUserRepository users, TimeProvider clock)
    {
        _users = users;
        _clock = clock;
    }

    public async Task<int> Handle(PruneRefreshTokensCommand request, CancellationToken ct)
    {
        var cutoff = _clock.GetUtcNow();
        var total = 0;
        int deleted;

        do
        {
            deleted = await _users.DeleteRefreshTokensExpiredBeforeAsync(cutoff, BatchSize, ct);
            total += deleted;
        }
        while (deleted == BatchSize);

        return total;
    }
}
