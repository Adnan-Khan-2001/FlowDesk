using FlowDesk.Domain.Common;
using FlowDesk.Domain.Requests;

namespace FlowDesk.Application.Dashboard;

public sealed record StatusCount(RequestStatus Status, int Count);

public sealed record TypeCount(Guid TypeId, string Name, int Count);

/// <param name="Open">Submitted and not yet completed, rejected or cancelled.</param>
/// <param name="Overdue">Open and past the due time.</param>
/// <param name="MedianCycleHours">Submission to completion, or null when nothing has been completed.</param>
/// <param name="ByStatus">Every status, including those with no requests.</param>
/// <param name="ByType">Only types that have requests, largest first.</param>
public sealed record DashboardDto(
    int Total,
    int Open,
    int Overdue,
    double? MedianCycleHours,
    IReadOnlyList<StatusCount> ByStatus,
    IReadOnlyList<TypeCount> ByType);

public interface IDashboardQueries
{
    /// <summary>Counts only the requests the actor may see. Both dates are included.</summary>
    Task<DashboardDto> GetAsync(DateOnly? createdFrom, DateOnly? createdTo, Actor actor, CancellationToken cancellationToken);
}
