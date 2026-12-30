namespace FlowDesk.Domain.Requests;

public enum RequestStatus
{
    Draft,
    Submitted,
    InReview,
    Approved,
    InProgress,
    Completed,
    Rejected,
    Cancelled,
}

public enum Priority
{
    Low,
    Normal,
    High,
    Urgent,
}

public enum Decision
{
    Approved,
    Rejected,
}

public enum ActivityAction
{
    Created,
    Submitted,
    StepApproved,
    Approved,
    Rejected,
    Cancelled,
    Assigned,
    Started,
    Completed,
}
