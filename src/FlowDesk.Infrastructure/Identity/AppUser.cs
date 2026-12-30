using FlowDesk.Domain.Approvals;
using Microsoft.AspNetCore.Identity;

namespace FlowDesk.Infrastructure.Identity;

public sealed class AppUser : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }

    public ICollection<UserApproverRole> ApproverRoles { get; } = [];
}

public sealed class UserApproverRole
{
    public Guid UserId { get; set; }

    public ApproverRole ApproverRole { get; set; }
}
