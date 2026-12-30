using FlowDesk.Api.Security;
using FlowDesk.Application.Common;
using FlowDesk.Application.Notifications;
using Microsoft.AspNetCore.Mvc;

namespace FlowDesk.Api.Controllers;

[ApiController]
[Route("api/notifications")]
public sealed class NotificationsController(
    NotificationService notifications, INotificationQueries queries, CurrentActor current) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<NotificationDto>> List(
        [FromQuery] PageQuery page, CancellationToken cancellationToken, [FromQuery] bool unreadOnly = false) =>
        queries.ListAsync(current.Id, unreadOnly, page.ToPage(), cancellationToken);

    [HttpPost("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        await notifications.MarkReadAsync(id, current.Id, cancellationToken);
        return NoContent();
    }
}
