using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using FlowDesk.Api.Security;
using FlowDesk.Application.Accounts;
using FlowDesk.Application.Common;
using FlowDesk.Application.Requests;
using FlowDesk.Domain.Common;
using FlowDesk.Domain.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowDesk.Api.Controllers;

public sealed record CreateRequestBody([Required] Guid? TypeId, [Required] Priority? Priority, Dictionary<string, JsonElement> Payload);

public sealed record EditRequestBody([Required] Priority? Priority, Dictionary<string, JsonElement> Payload, byte[] RowVersion);

public sealed record RowVersionBody(byte[] RowVersion);

public sealed record CommentBody(byte[] RowVersion, [StringLength(1000)] string? Comment);

public sealed record AssignBody(byte[] RowVersion, [Required] Guid? AssigneeId);

public sealed class RequestListQuery : PageQuery, IValidatableObject
{
    private static readonly Dictionary<string, RequestSort> Sorts = new()
    {
        ["createdAt"] = RequestSort.CreatedAt,
        ["dueAt"] = RequestSort.DueAt,
        ["priority"] = RequestSort.Priority,
    };

    public RequestView View { get; init; } = RequestView.All;

    public RequestStatus[] Status { get; init; } = [];

    public Priority[] Priority { get; init; } = [];

    public Guid[] TypeId { get; init; } = [];

    public bool? Overdue { get; init; }

    public DateOnly? CreatedFrom { get; init; }

    public DateOnly? CreatedTo { get; init; }

    public string Sort { get; init; } = "-createdAt";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Sorts.ContainsKey(Sort.TrimStart('-')))
        {
            yield return new ValidationResult($"Sort by one of: {string.Join(", ", Sorts.Keys)}.", [nameof(Sort)]);
        }

        if (CreatedFrom > CreatedTo)
        {
            yield return new ValidationResult("The start date cannot be after the end date.", [nameof(CreatedFrom)]);
        }

        if (CreatedTo == DateOnly.MaxValue)
        {
            yield return new ValidationResult("Enter an earlier end date.", [nameof(CreatedTo)]);
        }
    }

    internal RequestFilter ToFilter() => new(
        View, Status, Priority, TypeId, Overdue, CreatedFrom, CreatedTo, Sorts[Sort.TrimStart('-')], Sort.StartsWith('-'));
}

[ApiController]
[Route("api/requests")]
public sealed class RequestsController(RequestService requests, IRequestQueries queries, CurrentActor current) : ControllerBase
{
    [HttpGet]
    public async Task<PagedResult<RequestSummaryDto>> List([FromQuery] RequestListQuery query, CancellationToken cancellationToken) =>
        await queries.ListAsync(query.ToFilter(), query.ToPage(), await current.GetAsync(cancellationToken), cancellationToken);

    [HttpGet("{id:guid}")]
    public async Task<RequestDetailDto> Get(Guid id, CancellationToken cancellationToken) =>
        await queries.FindAsync(id, await current.GetAsync(cancellationToken), cancellationToken) ?? throw new NotFoundException();

    [HttpPost]
    [Authorize(Roles = AppRoles.Requester)]
    [ProducesResponseType<RequestDetailDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateRequestBody body, CancellationToken cancellationToken)
    {
        var actor = await current.GetAsync(cancellationToken);
        var id = await requests.CreateDraftAsync(actor, body.TypeId!.Value, body.Priority!.Value, body.Payload, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id }, await Get(id, cancellationToken));
    }

    [HttpPut("{id:guid}")]
    public Task<RequestDetailDto> Edit(Guid id, EditRequestBody body, CancellationToken cancellationToken) =>
        Change(id, actor => requests.EditAsync(actor, id, body.RowVersion, body.Priority!.Value, body.Payload, cancellationToken), cancellationToken);

    [HttpPost("{id:guid}/submit")]
    public Task<RequestDetailDto> Submit(Guid id, RowVersionBody body, CancellationToken cancellationToken) =>
        Change(id, actor => requests.SubmitAsync(actor, id, body.RowVersion, cancellationToken), cancellationToken);

    [HttpPost("{id:guid}/approve")]
    public Task<RequestDetailDto> Approve(Guid id, CommentBody body, CancellationToken cancellationToken) =>
        Change(id, actor => requests.ApproveAsync(actor, id, body.RowVersion, body.Comment, cancellationToken), cancellationToken);

    [HttpPost("{id:guid}/reject")]
    public Task<RequestDetailDto> Reject(Guid id, CommentBody body, CancellationToken cancellationToken) =>
        Change(id, actor => requests.RejectAsync(actor, id, body.RowVersion, body.Comment, cancellationToken), cancellationToken);

    [HttpPost("{id:guid}/assign")]
    [Authorize(Roles = AppRoles.Admin)]
    public Task<RequestDetailDto> Assign(Guid id, AssignBody body, CancellationToken cancellationToken) =>
        Change(id, actor => requests.AssignAsync(actor, id, body.RowVersion, body.AssigneeId!.Value, cancellationToken), cancellationToken);

    [HttpPost("{id:guid}/start")]
    public Task<RequestDetailDto> Start(Guid id, RowVersionBody body, CancellationToken cancellationToken) =>
        Change(id, actor => requests.StartAsync(actor, id, body.RowVersion, cancellationToken), cancellationToken);

    [HttpPost("{id:guid}/complete")]
    public Task<RequestDetailDto> Complete(Guid id, RowVersionBody body, CancellationToken cancellationToken) =>
        Change(id, actor => requests.CompleteAsync(actor, id, body.RowVersion, cancellationToken), cancellationToken);

    [HttpPost("{id:guid}/cancel")]
    public Task<RequestDetailDto> Cancel(Guid id, RowVersionBody body, CancellationToken cancellationToken) =>
        Change(id, actor => requests.CancelAsync(actor, id, body.RowVersion, cancellationToken), cancellationToken);

    private async Task<RequestDetailDto> Change(Guid id, Func<Actor, Task> change, CancellationToken cancellationToken)
    {
        await change(await current.GetAsync(cancellationToken));
        return await Get(id, cancellationToken);
    }
}
