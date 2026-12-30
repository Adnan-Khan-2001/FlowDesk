using FlowDesk.Application.Common;

namespace FlowDesk.Application.Notifications;

public sealed record NotificationDto(Guid Id, Guid RequestId, string Message, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt);

public interface INotificationQueries
{
    Task<PagedResult<NotificationDto>> ListAsync(Guid userId, bool unreadOnly, PageRequest page, CancellationToken cancellationToken);
}

public sealed class NotificationService(IWorkflowStore store, TimeProvider clock)
{
    public async Task MarkReadAsync(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var notification = await store.FindNotificationAsync(id, userId, cancellationToken) ?? throw new NotFoundException();
        notification.MarkRead(clock.GetUtcNow());
        await store.SaveAsync(cancellationToken);
    }
}
