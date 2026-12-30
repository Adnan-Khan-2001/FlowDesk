using System.Linq.Expressions;
using FlowDesk.Application.Requests;
using FlowDesk.Domain.Common;
using FlowDesk.Domain.Requests;

namespace FlowDesk.Infrastructure.Queries;

/// <summary>Who can see which requests. Every read of a request starts here.</summary>
internal static class Visibility
{
    /// <summary>The requests in one of the user's lists. The first three hold only requests the user can already see.</summary>
    public static IQueryable<Request> InView(this IQueryable<Request> requests, RequestView view, Actor actor) => view switch
    {
        RequestView.Mine => requests.Where(r => r.RequesterId == actor.Id),
        RequestView.Inbox => requests.Where(DecidableBy(actor)),
        RequestView.Queue when actor.IsAgent => requests.Where(r => r.AssigneeId == actor.Id),
        RequestView.Queue => requests.Where(r => false),
        _ => requests.VisibleTo(actor),
    };

    public static IQueryable<Request> VisibleTo(this IQueryable<Request> requests, Actor actor)
    {
        if (actor.IsAdmin)
        {
            return requests;
        }

        // One list of IDs per rule lets each use its own index. A single condition joined with "or" makes the
        // database test every request against every rule, which is slow for approvers. See docs/erd.md.
        var visible = requests.Where(r => r.RequesterId == actor.Id).Select(r => r.Id)
            .Concat(requests.SelectMany(r => r.Approvals).Where(a => a.ActorId == actor.Id).Select(a => a.RequestId));
        if (actor.IsAgent)
        {
            visible = visible.Concat(requests.Where(r => r.AssigneeId == actor.Id).Select(r => r.Id));
        }

        if (actor.IsApprover)
        {
            visible = visible.Concat(requests.Where(DecidableBy(actor)).Select(r => r.Id));
        }

        return requests.Where(r => visible.Contains(r.Id));
    }

    /// <summary>Requests whose current step this user can decide. Their own requests never qualify.</summary>
    private static Expression<Func<Request, bool>> DecidableBy(Actor actor)
    {
        if (!actor.IsApprover)
        {
            return r => false;
        }

        var roles = actor.ApproverRoles.ToArray();
        return r => r.CurrentStepSequence != null
            && r.RequesterId != actor.Id
            && r.Version.Steps.Any(s => s.Sequence == r.CurrentStepSequence && roles.Contains(s.ApproverRole));
    }
}
