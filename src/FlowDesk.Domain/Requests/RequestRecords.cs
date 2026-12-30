namespace FlowDesk.Domain.Requests;

/// <summary>One decision on one step. The database allows only one for each request and step.</summary>
public sealed class Approval
{
    private Approval()
    {
    }

    internal Approval(Guid requestId, Guid stepId, Guid actorId, Decision decision, string? comment, DateTimeOffset now)
    {
        Id = Guid.CreateVersion7();
        RequestId = requestId;
        StepId = stepId;
        ActorId = actorId;
        Decision = decision;
        Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        DecidedAt = now;
    }

    public Guid Id { get; private set; }

    public Guid RequestId { get; private set; }

    public Guid StepId { get; private set; }

    public Guid ActorId { get; private set; }

    public Decision Decision { get; private set; }

    public string? Comment { get; private set; }

    public DateTimeOffset DecidedAt { get; private set; }
}

/// <summary>An entry in a request's history. Entries are only ever added.</summary>
public sealed class Activity
{
    private Activity()
    {
    }

    internal Activity(
        Guid requestId, int sequence, Guid actorId, ActivityAction action, RequestStatus? from, RequestStatus? to, DateTimeOffset now)
    {
        Id = Guid.CreateVersion7();
        RequestId = requestId;
        Sequence = sequence;
        ActorId = actorId;
        Action = action;
        FromStatus = from;
        ToStatus = to;
        At = now;
    }

    public Guid Id { get; private set; }

    public Guid RequestId { get; private set; }

    /// <summary>Orders entries recorded at the same moment.</summary>
    public int Sequence { get; private set; }

    public Guid ActorId { get; private set; }

    public ActivityAction Action { get; private set; }

    public RequestStatus? FromStatus { get; private set; }

    public RequestStatus? ToStatus { get; private set; }

    public DateTimeOffset At { get; private set; }
}

public sealed class Notification
{
    private Notification()
    {
    }

    public Notification(Guid userId, Guid requestId, string message, DateTimeOffset now)
    {
        Id = Guid.CreateVersion7();
        UserId = userId;
        RequestId = requestId;
        Message = message;
        CreatedAt = now;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public Guid RequestId { get; private set; }

    public string Message { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? ReadAt { get; private set; }

    public void MarkRead(DateTimeOffset now) => ReadAt ??= now;
}
