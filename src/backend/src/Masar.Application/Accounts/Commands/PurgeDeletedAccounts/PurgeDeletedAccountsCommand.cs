using MediatR;
using Masar.Application.Common.Interfaces;

namespace Masar.Application.Accounts.Commands.PurgeDeletedAccounts;

/// <summary>
/// Hard-deletes accounts whose deletion was requested more than the retention
/// window ago (NFR-08, R-27). Run on a schedule, never from an HTTP request.
/// </summary>
public record PurgeDeletedAccountsCommand : IRequest<int>;

public class PurgeDeletedAccountsCommandHandler : IRequestHandler<PurgeDeletedAccountsCommand, int>
{
    public static readonly TimeSpan RetentionWindow = TimeSpan.FromDays(30);

    private readonly IUserRepository _users;
    private readonly TimeProvider _clock;

    public PurgeDeletedAccountsCommandHandler(IUserRepository users, TimeProvider clock)
    {
        _users = users;
        _clock = clock;
    }

    public Task<int> Handle(PurgeDeletedAccountsCommand request, CancellationToken ct)
    {
        var cutoff = _clock.GetUtcNow().Subtract(RetentionWindow);
        return _users.DeleteUsersScheduledForDeletionBeforeAsync(cutoff, ct);
    }
}
