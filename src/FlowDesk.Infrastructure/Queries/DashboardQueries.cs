using FlowDesk.Application.Dashboard;
using FlowDesk.Domain.Common;
using FlowDesk.Domain.Requests;
using FlowDesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowDesk.Infrastructure.Queries;

internal sealed class DashboardQueries(FlowDeskDbContext db, TimeProvider clock) : IDashboardQueries
{
    public async Task<DashboardDto> GetAsync(
        DateOnly? createdFrom, DateOnly? createdTo, Actor actor, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var requests = db.Requests.AsNoTracking().VisibleTo(actor).CreatedBetween(createdFrom, createdTo);

        var statuses = await requests
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count(), PastDue = g.Count(r => r.DueAt < now) })
            .ToDictionaryAsync(s => s.Status, cancellationToken);
        var open = statuses.Values.Where(s => RequestFilters.OpenStatuses.Contains(s.Status)).ToArray();

        var types = await requests
            .GroupBy(r => new { r.TypeId, r.Type.Name })
            .Select(g => new { g.Key.TypeId, g.Key.Name, Count = g.Count() })
            .OrderByDescending(t => t.Count).ThenBy(t => t.Name)
            .ToListAsync(cancellationToken);

        return new DashboardDto(
            statuses.Values.Sum(s => s.Count),
            open.Sum(s => s.Count),
            open.Sum(s => s.PastDue),
            await MedianCycleHoursAsync(requests, statuses.GetValueOrDefault(RequestStatus.Completed)?.Count ?? 0, cancellationToken),
            [.. Enum.GetValues<RequestStatus>().Select(s => new StatusCount(s, statuses.GetValueOrDefault(s)?.Count ?? 0))],
            [.. types.Select(t => new TypeCount(t.TypeId, t.Name, t.Count))]);
    }

    /// <summary>Reads only the middle one or two durations, so the work stays in the database.</summary>
    private static async Task<double?> MedianCycleHoursAsync(
        IQueryable<Request> requests, int completed, CancellationToken cancellationToken)
    {
        if (completed == 0)
        {
            return null;
        }

        var middle = await requests
            .Where(r => r.Status == RequestStatus.Completed)
            .Select(r => EF.Functions.DateDiffSecond(r.SubmittedAt, r.CompletedAt))
            .OrderBy(seconds => seconds)
            .Skip((completed - 1) / 2)
            .Take(completed % 2 == 0 ? 2 : 1)
            .ToListAsync(cancellationToken);
        return middle.Average() is { } seconds ? Math.Round(seconds / 3600, 1) : null;
    }
}
