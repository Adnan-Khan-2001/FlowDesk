using FlowDesk.Domain.Approvals;

namespace FlowDesk.Domain.Common;

/// <summary>The signed-in user, described by what the workflow rules need to know.</summary>
public sealed record Actor(
    Guid Id,
    bool IsAdmin,
    bool IsAgent,
    bool IsApprover,
    IReadOnlySet<ApproverRole> ApproverRoles)
{
    public bool CanDecideAs(ApproverRole role) => IsApprover && ApproverRoles.Contains(role);
}
