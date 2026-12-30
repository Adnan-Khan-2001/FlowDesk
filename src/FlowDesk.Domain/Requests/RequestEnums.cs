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

/// <summary>What a user can do to a request.</summary>
public enum RequestAction
{
    Edit,
    Submit,
    Cancel,
    Approve,
    Reject,
    Assign,
    Start,
    Complete,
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
