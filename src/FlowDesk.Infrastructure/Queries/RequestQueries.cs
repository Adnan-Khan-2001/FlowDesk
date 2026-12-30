using System.Linq.Expressions;
using FlowDesk.Application.Common;
using FlowDesk.Application.Requests;
using FlowDesk.Domain.Common;
using FlowDesk.Domain.Requests;
using FlowDesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowDesk.Infrastructure.Queries;

internal sealed class RequestQueries(FlowDeskDbContext db, TimeProvider clock) : IRequestQueries
{
    private static readonly RequestStatus[] OpenStatuses =
        [RequestStatus.Submitted, RequestStatus.InReview, RequestStatus.Approved, RequestStatus.InProgress];

    public async Task<PagedResult<RequestSummaryDto>> ListAsync(
        RequestFilter filter, PageRequest page, Actor actor, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var requests = Apply(filter, db.Requests.AsNoTracking().VisibleTo(actor), actor, now);
        var total = await requests.CountAsync(cancellationToken);
        var items = await Sort(requests, filter)
            .Skip(page.Skip).Take(page.PageSize)
            .Select(r => new RequestSummaryDto(
                r.Id,
                r.Number,
                r.Type.Name,
                r.Priority,
                r.Status,
                db.Users.Where(u => u.Id == r.RequesterId).Select(u => new UserRef(u.Id, u.DisplayName)).First(),
                db.Users.Where(u => u.Id == r.AssigneeId).Select(u => new UserRef(u.Id, u.DisplayName)).FirstOrDefault(),
                r.CreatedAt,
                r.SubmittedAt,
                r.DueAt,
                OpenStatuses.Contains(r.Status) && r.DueAt < now))
            .ToListAsync(cancellationToken);
        return new PagedResult<RequestSummaryDto>(items, page.Page, page.PageSize, total);
    }

    public async Task<RequestDetailDto?> FindAsync(Guid id, Actor actor, CancellationToken cancellationToken)
    {
        var request = await db.Requests
            .AsNoTrackingWithIdentityResolution()
            .VisibleTo(actor)
            .Include(r => r.Type).ThenInclude(t => t.Versions).ThenInclude(v => v.Steps)
            .Include(r => r.Approvals)
            .Include(r => r.Activities)
            .AsSplitQuery()
            .SingleOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (request is null)
        {
            return null;
        }

        var userIds = request.Activities.Select(a => a.ActorId)
            .Concat(request.Approvals.Select(a => a.ActorId))
            .Append(request.RequesterId)
            .Append(request.AssigneeId ?? request.RequesterId)
            .Distinct()
            .ToArray();
        var users = await db.Users
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new UserRef(u.Id, u.DisplayName))
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        // A draft follows the template until it is submitted, so it shows the form it will be checked against.
        var version = request.Status == RequestStatus.Draft ? request.Type.CurrentVersion : request.Version;
        var approvals = request.Approvals.ToDictionary(a => a.StepId);

        return new RequestDetailDto(
            request.Id,
            request.Number,
            request.TypeId,
            request.Type.Name,
            version.Version,
            request.Priority,
            request.Status,
            users[request.RequesterId],
            request.AssigneeId is { } assigneeId ? users[assigneeId] : null,
            request.CreatedAt,
            request.SubmittedAt,
            request.DueAt,
            request.CompletedAt,
            request.IsOverdue(clock.GetUtcNow()),
            version.Form,
            request.Payload,
            [.. version.Steps.OrderBy(s => s.Sequence).Select(step =>
            {
                var approval = approvals.GetValueOrDefault(step.Id);
                return new ApprovalStepDto(
                    step.Sequence,
                    step.ApproverRole,
                    step.Sequence == request.CurrentStepSequence,
                    approval?.Decision,
                    approval is null ? null : users[approval.ActorId],
                    approval?.Comment,
                    approval?.DecidedAt);
            })],
            [.. request.Activities.OrderBy(a => a.Sequence)
                .Select(a => new ActivityDto(a.Action, a.FromStatus, a.ToStatus, users[a.ActorId], a.At))],
            request.ActionsFor(actor),
            request.RowVersion);
    }

    private static IQueryable<Request> Apply(RequestFilter filter, IQueryable<Request> requests, Actor actor, DateTimeOffset now)
    {
        requests = filter.View switch
        {
            RequestView.Mine => requests.Where(r => r.RequesterId == actor.Id),
            RequestView.Inbox => requests.Where(Visibility.DecidableBy(actor)),
            RequestView.Queue => requests.Where(r => r.AssigneeId == actor.Id),
            _ => requests,
        };

        if (filter.Statuses.Count > 0)
        {
            requests = requests.Where(r => filter.Statuses.Contains(r.Status));
        }

        if (filter.Priorities.Count > 0)
        {
            requests = requests.Where(r => filter.Priorities.Contains(r.Priority));
        }

        if (filter.TypeIds.Count > 0)
        {
            requests = requests.Where(r => filter.TypeIds.Contains(r.TypeId));
        }

        if (filter.Overdue is { } overdue)
        {
            requests = overdue
                ? requests.Where(r => OpenStatuses.Contains(r.Status) && r.DueAt < now)
                : requests.Where(r => !OpenStatuses.Contains(r.Status) || r.DueAt >= now);
        }

        if (filter.CreatedFrom is { } from)
        {
            var start = StartOfDay(from);
            requests = requests.Where(r => r.CreatedAt >= start);
        }

        if (filter.CreatedTo is { } to)
        {
            var end = StartOfDay(to.AddDays(1));
            requests = requests.Where(r => r.CreatedAt < end);
        }

        return requests;
    }

    private static IQueryable<Request> Sort(IQueryable<Request> requests, RequestFilter filter)
    {
        // The database stores priority as text, so its order has to be spelled out.
        Expression<Func<Request, int>> byPriority = r =>
            r.Priority == Priority.Urgent ? 3 : r.Priority == Priority.High ? 2 : r.Priority == Priority.Normal ? 1 : 0;

        var sorted = (filter.Sort, filter.Descending) switch
        {
            (RequestSort.DueAt, false) => requests.OrderBy(r => r.DueAt),
            (RequestSort.DueAt, true) => requests.OrderByDescending(r => r.DueAt),
            (RequestSort.Priority, false) => requests.OrderBy(byPriority),
            (RequestSort.Priority, true) => requests.OrderByDescending(byPriority),
            (_, false) => requests.OrderBy(r => r.CreatedAt),
            _ => requests.OrderByDescending(r => r.CreatedAt),
        };

        // A unique last column keeps pages stable.
        return sorted.ThenByDescending(r => r.Number);
    }

    private static DateTimeOffset StartOfDay(DateOnly date) => new(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
