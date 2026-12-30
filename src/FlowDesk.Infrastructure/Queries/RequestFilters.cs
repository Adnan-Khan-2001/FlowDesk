using FlowDesk.Domain.Requests;
using Microsoft.EntityFrameworkCore;

namespace FlowDesk.Infrastructure.Queries;

/// <summary>Conditions shared by the request list and the dashboard, so their numbers always agree.</summary>
internal static class RequestFilters
{
    public static readonly RequestStatus[] OpenStatuses =
        [RequestStatus.Submitted, RequestStatus.InReview, RequestStatus.Approved, RequestStatus.InProgress];

    public static IQueryable<Request> CreatedBetween(this IQueryable<Request> requests, DateOnly? from, DateOnly? to)
    {
        if (from is { } first)
        {
            var start = StartOfDay(first);
            requests = requests.Where(r => r.CreatedAt >= start);
        }

        if (to is { } last)
        {
            var end = StartOfDay(last.AddDays(1));
            requests = requests.Where(r => r.CreatedAt < end);
        }

        return requests;
    }

    /// <summary>Loads the version a request uses and the current one, but not the rest of the template's history.</summary>
    public static IQueryable<Request> WithTemplate(this IQueryable<Request> requests) =>
        requests
            .Include(r => r.Version).ThenInclude(v => v.Steps)
            .Include(r => r.Type).ThenInclude(t => t.Versions.OrderByDescending(v => v.Version).Take(1)).ThenInclude(v => v.Steps);

    private static DateTimeOffset StartOfDay(DateOnly date) => new(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
