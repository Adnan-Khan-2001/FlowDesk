using FlowDesk.Application.Accounts;
using FlowDesk.Application.Common;
using FlowDesk.Domain.Approvals;
using FlowDesk.Domain.Common;
using FlowDesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowDesk.Infrastructure.Identity;

internal sealed class UserDirectory(FlowDeskDbContext db) : IUserDirectory
{
    public async Task<Actor?> FindActorAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await db.Users
            .Where(u => u.Id == userId)
            .Select(u => new
            {
                Roles = db.UserRoles.Where(ur => ur.UserId == u.Id)
                    .Join(db.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name).ToList(),
                ApproverRoles = u.ApproverRoles.Select(r => r.ApproverRole).ToList(),
            })
            .AsSplitQuery()
            .SingleOrDefaultAsync(cancellationToken);

        return user is null
            ? null
            : new Actor(
                userId,
                user.Roles.Contains(AppRoles.Admin),
                user.Roles.Contains(AppRoles.Agent),
                user.Roles.Contains(AppRoles.Approver),
                user.ApproverRoles.ToHashSet());
    }

    public async Task<IReadOnlyList<Guid>> ApproversAsync(ApproverRole role, Guid exceptUserId, CancellationToken cancellationToken) =>
        await InRole(AppRoles.Approver)
            .Where(u => u.Id != exceptUserId && u.ApproverRoles.Any(r => r.ApproverRole == role))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlySet<ApproverRole>> CoveredRolesAsync(Guid exceptUserId, CancellationToken cancellationToken) =>
        await InRole(AppRoles.Approver)
            .Where(u => u.Id != exceptUserId)
            .SelectMany(u => u.ApproverRoles.Select(r => r.ApproverRole))
            .Distinct()
            .ToHashSetAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> AdminsAsync(CancellationToken cancellationToken) =>
        await InRole(AppRoles.Admin).Select(u => u.Id).ToListAsync(cancellationToken);

    public Task<bool> IsAgentAsync(Guid userId, CancellationToken cancellationToken) =>
        InRole(AppRoles.Agent).AnyAsync(u => u.Id == userId, cancellationToken);

    public async Task<PagedResult<AgentDto>> ListAgentsAsync(PageRequest page, CancellationToken cancellationToken)
    {
        var agents = InRole(AppRoles.Agent);
        var total = await agents.CountAsync(cancellationToken);
        var items = await agents
            .OrderBy(u => u.DisplayName).ThenBy(u => u.Id)
            .Skip(page.Skip).Take(page.PageSize)
            .Select(u => new AgentDto(u.Id, u.DisplayName))
            .ToListAsync(cancellationToken);
        return new PagedResult<AgentDto>(items, page.Page, page.PageSize, total);
    }

    private IQueryable<AppUser> InRole(string role) =>
        db.Users.Where(u => db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == role)));
}
