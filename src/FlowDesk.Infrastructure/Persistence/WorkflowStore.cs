using FlowDesk.Application.Common;
using FlowDesk.Domain.Common;
using FlowDesk.Domain.Requests;
using FlowDesk.Domain.Templates;
using FlowDesk.Infrastructure.Queries;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FlowDesk.Infrastructure.Persistence;

internal sealed class WorkflowStore(FlowDeskDbContext db) : IWorkflowStore
{
    private const int UniqueConstraintViolation = 2627;
    private const int UniqueIndexViolation = 2601;

    public async Task<Request?> FindRequestAsync(Guid id, Actor actor, CancellationToken cancellationToken)
    {
        var request = await db.Requests
            .VisibleTo(actor)
            .WithTemplate()
            .Include(r => r.Approvals)
            .Include(r => r.Activities)
            .AsSplitQuery()
            .SingleOrDefaultAsync(r => r.Id == id, cancellationToken);

        // These are separate queries. If someone saved a change in between, old and new data would be mixed.
        if (request is not null
            && !await db.Requests.AnyAsync(r => r.Id == id && r.RowVersion == request.RowVersion, cancellationToken))
        {
            throw ConflictException.Stale();
        }

        return request;
    }

    public Task<bool> WasDecidedByAnotherAsync(Guid id, Actor actor, CancellationToken cancellationToken)
    {
        var roles = actor.IsApprover ? actor.ApproverRoles.ToArray() : [];
        return db.Requests.AnyAsync(
            r => r.Id == id
                && r.RequesterId != actor.Id
                && r.Approvals.Any(a => r.Version.Steps.Any(s => s.Id == a.StepId && roles.Contains(s.ApproverRole))),
            cancellationToken);
    }

    public Task<RequestType?> FindTypeAsync(Guid id, CancellationToken cancellationToken) =>
        db.RequestTypes
            .Include(t => t.Versions.OrderByDescending(v => v.Version).Take(1)).ThenInclude(v => v.Steps)
            .AsSplitQuery()
            .SingleOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task<bool> TypeNameExistsAsync(string name, CancellationToken cancellationToken) =>
        db.RequestTypes.AnyAsync(t => t.Name == name, cancellationToken);

    public Task<Notification?> FindNotificationAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        db.Notifications.SingleOrDefaultAsync(n => n.Id == id && n.UserId == userId, cancellationToken);

    public void Add(Request request) => db.Requests.Add(request);

    public void Add(RequestType type) => db.RequestTypes.Add(type);

    public void Add(Notification notification) => db.Notifications.Add(notification);

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw ConflictException.Stale();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException { Number: UniqueConstraintViolation or UniqueIndexViolation })
        {
            // Someone else decided the same step, or published the same version, at the same moment.
            throw ConflictException.Stale();
        }
    }
}
