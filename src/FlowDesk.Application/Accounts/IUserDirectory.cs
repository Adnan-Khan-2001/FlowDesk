using FlowDesk.Application.Common;
using FlowDesk.Domain.Approvals;
using FlowDesk.Domain.Common;

namespace FlowDesk.Application.Accounts;

public sealed record AgentDto(Guid Id, string DisplayName);

public interface IUserDirectory
{
    /// <summary>Reads roles from the database, so a role change applies without signing in again.</summary>
    Task<Actor?> FindActorAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Everyone who can decide a step for this role, except one user.</summary>
    Task<IReadOnlyList<Guid>> ApproversAsync(ApproverRole role, Guid exceptUserId, CancellationToken cancellationToken);

    /// <summary>Approver roles held by at least one approver other than this user.</summary>
    Task<IReadOnlySet<ApproverRole>> CoveredRolesAsync(Guid exceptUserId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> AdminsAsync(CancellationToken cancellationToken);

    Task<bool> IsAgentAsync(Guid userId, CancellationToken cancellationToken);

    Task<PagedResult<AgentDto>> ListAgentsAsync(PageRequest page, CancellationToken cancellationToken);
}
