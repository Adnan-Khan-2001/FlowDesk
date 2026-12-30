namespace FlowDesk.Domain.Approvals;

/// <summary>
/// The business responsibility an approval step is routed to. This is separate from the
/// application role "Approver", which only grants access to approval features.
/// </summary>
public enum ApproverRole
{
    Manager,
    ITLead,
    HRLead,
    ProcurementLead,
    Finance,
}
