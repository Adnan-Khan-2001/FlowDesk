using System.Text.Json;
using FlowDesk.Application.Common;
using FlowDesk.Domain.Approvals;
using FlowDesk.Domain.Common;
using FlowDesk.Domain.Requests;
using FlowDesk.Domain.Templates;

namespace FlowDesk.Application.Requests;

public enum RequestView
{
    All,
    Mine,
    Inbox,
    Queue,
}

public enum RequestSort
{
    CreatedAt,
    DueAt,
    Priority,
}

public sealed record RequestFilter(
    RequestView View,
    IReadOnlyList<RequestStatus> Statuses,
    IReadOnlyList<Priority> Priorities,
    IReadOnlyList<Guid> TypeIds,
    bool? Overdue,
    DateOnly? CreatedFrom,
    DateOnly? CreatedTo,
    RequestSort Sort,
    bool Descending);

public sealed record UserRef(Guid Id, string DisplayName);

public sealed record RequestSummaryDto(
    Guid Id,
    int Number,
    string TypeName,
    Priority Priority,
    RequestStatus Status,
    UserRef Requester,
    UserRef? Assignee,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SubmittedAt,
    DateTimeOffset? DueAt,
    bool IsOverdue);

public sealed record ApprovalStepDto(
    int Sequence, ApproverRole ApproverRole, bool IsCurrent, Decision? Decision, UserRef? DecidedBy, string? Comment, DateTimeOffset? DecidedAt);

public sealed record ActivityDto(
    ActivityAction Action, RequestStatus? FromStatus, RequestStatus? ToStatus, UserRef Actor, DateTimeOffset At);

public sealed record RequestDetailDto(
    Guid Id,
    int Number,
    Guid TypeId,
    string TypeName,
    int Version,
    Priority Priority,
    RequestStatus Status,
    UserRef Requester,
    UserRef? Assignee,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SubmittedAt,
    DateTimeOffset? DueAt,
    DateTimeOffset? CompletedAt,
    bool IsOverdue,
    FormSchema FormSchema,
    IReadOnlyDictionary<string, JsonElement> Payload,
    IReadOnlyList<ApprovalStepDto> Steps,
    IReadOnlyList<ActivityDto> Timeline,
    IReadOnlyList<RequestAction> AllowedActions,
    byte[] RowVersion);

/// <summary>Every query returns only what the actor may see.</summary>
public interface IRequestQueries
{
    Task<PagedResult<RequestSummaryDto>> ListAsync(
        RequestFilter filter, PageRequest page, Actor actor, CancellationToken cancellationToken);

    Task<RequestDetailDto?> FindAsync(Guid id, Actor actor, CancellationToken cancellationToken);
}
