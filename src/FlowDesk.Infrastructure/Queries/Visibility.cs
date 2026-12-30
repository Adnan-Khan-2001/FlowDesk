using System.Linq.Expressions;
using FlowDesk.Domain.Common;
using FlowDesk.Domain.Requests;

namespace FlowDesk.Infrastructure.Queries;

/// <summary>Who can see which requests. Every read of a request goes through <see cref="VisibleTo"/>.</summary>
internal static class Visibility
{
    public static IQueryable<Request> VisibleTo(this IQueryable<Request> requests, Actor actor)
    {
        if (actor.IsAdmin)
        {
            return requests;
        }

        var visible = Or(r => r.RequesterId == actor.Id, r => r.Approvals.Any(a => a.ActorId == actor.Id));
        if (actor.IsAgent)
        {
            visible = Or(visible, r => r.AssigneeId == actor.Id);
        }

        if (actor.IsApprover)
        {
            visible = Or(visible, DecidableBy(actor));
        }

        return requests.Where(visible);
    }

    /// <summary>Requests whose current step this user can decide. Their own requests never qualify.</summary>
    public static Expression<Func<Request, bool>> DecidableBy(Actor actor)
    {
        if (!actor.IsApprover)
        {
            return r => false;
        }

        var roles = actor.ApproverRoles.ToArray();
        return r => r.RequesterId != actor.Id
            && r.Version.Steps.Any(s => s.Sequence == r.CurrentStepSequence && roles.Contains(s.ApproverRole));
    }

    private static Expression<Func<Request, bool>> Or(Expression<Func<Request, bool>> left, Expression<Func<Request, bool>> right)
    {
        var parameter = left.Parameters[0];
        var body = new ReplaceParameter(right.Parameters[0], parameter).Visit(right.Body);
        return Expression.Lambda<Func<Request, bool>>(Expression.OrElse(left.Body, body), parameter);
    }

    private sealed class ReplaceParameter(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : node;
    }
}
