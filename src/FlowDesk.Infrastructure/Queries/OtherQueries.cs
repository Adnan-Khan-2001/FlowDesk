using FlowDesk.Application.Common;
using FlowDesk.Application.Notifications;
using FlowDesk.Application.Templates;
using FlowDesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowDesk.Infrastructure.Queries;

internal sealed class RequestTypeQueries(FlowDeskDbContext db) : IRequestTypeQueries
{
    public async Task<PagedResult<RequestTypeDto>> ListAsync(bool includeInactive, PageRequest page, CancellationToken cancellationToken)
    {
        var types = db.RequestTypes.AsNoTracking().Where(t => includeInactive || t.Active);
        var total = await types.CountAsync(cancellationToken);
        var items = await types
            .OrderBy(t => t.Name)
            .Skip(page.Skip).Take(page.PageSize)
            .Include(t => t.Versions.OrderByDescending(v => v.Version).Take(1)).ThenInclude(v => v.Steps)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
        return new PagedResult<RequestTypeDto>([.. items.Select(RequestTypeService.ToDto)], page.Page, page.PageSize, total);
    }
}

internal sealed class NotificationQueries(FlowDeskDbContext db) : INotificationQueries
{
    public async Task<PagedResult<NotificationDto>> ListAsync(
        Guid userId, bool unreadOnly, PageRequest page, CancellationToken cancellationToken)
    {
        var notifications = db.Notifications.Where(n => n.UserId == userId && (!unreadOnly || n.ReadAt == null));
        var total = await notifications.CountAsync(cancellationToken);
        var items = await notifications
            .OrderByDescending(n => n.CreatedAt).ThenBy(n => n.Id)
            .Skip(page.Skip).Take(page.PageSize)
            .Select(n => new NotificationDto(n.Id, n.RequestId, n.Message, n.CreatedAt, n.ReadAt))
            .ToListAsync(cancellationToken);
        return new PagedResult<NotificationDto>(items, page.Page, page.PageSize, total);
    }
}
