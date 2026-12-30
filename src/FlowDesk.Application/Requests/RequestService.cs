using System.Text.Json;
using FlowDesk.Application.Accounts;
using FlowDesk.Application.Common;
using FlowDesk.Domain.Common;
using FlowDesk.Domain.Requests;

namespace FlowDesk.Application.Requests;

/// <summary>
/// The request use cases. Each one loads what the actor may see, applies a domain rule, and saves the change,
/// its history and its notifications together (BR-14).
/// </summary>
public sealed class RequestService(IWorkflowStore store, IUserDirectory users, TimeProvider clock)
{
    public async Task<Guid> CreateDraftAsync(
        Actor actor, Guid typeId, Priority priority, IReadOnlyDictionary<string, JsonElement> payload, CancellationToken cancellationToken)
    {
        var type = await store.FindTypeAsync(typeId, cancellationToken);
        if (type is null)
        {
            throw Invalid("typeId", "Choose an existing request type.");
        }

        var request = Request.CreateDraft(type, actor.Id, priority, payload, clock.GetUtcNow());
        store.Add(request);
        await store.SaveAsync(cancellationToken);
        return request.Id;
    }

    public Task EditAsync(
        Actor actor, Guid id, byte[] rowVersion, Priority priority, IReadOnlyDictionary<string, JsonElement> payload, CancellationToken cancellationToken) =>
        ChangeAsync(actor, id, rowVersion, (request, _) =>
        {
            request.Edit(actor.Id, priority, payload);
            return Task.CompletedTask;
        }, cancellationToken);

    public Task SubmitAsync(Actor actor, Guid id, byte[] rowVersion, CancellationToken cancellationToken) =>
        ChangeAsync(actor, id, rowVersion, async (request, now) =>
        {
            request.Submit(actor.Id, await users.CoveredRolesAsync(request.RequesterId, cancellationToken), now);
            await NotifyCurrentApproversAsync(request, "is waiting for your approval", now, cancellationToken);
        }, cancellationToken);

    public Task ApproveAsync(Actor actor, Guid id, byte[] rowVersion, string? comment, CancellationToken cancellationToken) =>
        ChangeAsync(actor, id, rowVersion, async (request, now) =>
        {
            request.Approve(actor, comment, now);
            if (request.CurrentStep is not null)
            {
                await NotifyCurrentApproversAsync(request, "is waiting for your approval", now, cancellationToken);
                return;
            }

            Notify([request.RequesterId], request, "was approved", now);
            Notify(await users.AdminsAsync(cancellationToken), request, "is ready to assign", now);
        }, cancellationToken);

    public Task RejectAsync(Actor actor, Guid id, byte[] rowVersion, string? reason, CancellationToken cancellationToken) =>
        ChangeAsync(actor, id, rowVersion, (request, now) =>
        {
            request.Reject(actor, reason, now);
            Notify([request.RequesterId], request, "was rejected", now);
            return Task.CompletedTask;
        }, cancellationToken);

    public Task CancelAsync(Actor actor, Guid id, byte[] rowVersion, CancellationToken cancellationToken) =>
        ChangeAsync(actor, id, rowVersion, async (request, now) =>
        {
            // Cancelling clears the current step, so its approvers are looked up first.
            await NotifyCurrentApproversAsync(request, "was cancelled by the requester", now, cancellationToken);
            request.Cancel(actor.Id, now);
        }, cancellationToken);

    public Task AssignAsync(Actor actor, Guid id, byte[] rowVersion, Guid assigneeId, CancellationToken cancellationToken) =>
        ChangeAsync(actor, id, rowVersion, async (request, now) =>
        {
            if (!await users.IsAgentAsync(assigneeId, cancellationToken))
            {
                throw Invalid("assigneeId", "Choose a user who is an agent.");
            }

            request.Assign(actor, assigneeId, now);
            Notify([assigneeId], request, "was assigned to you", now);
        }, cancellationToken);

    public Task StartAsync(Actor actor, Guid id, byte[] rowVersion, CancellationToken cancellationToken) =>
        ChangeAsync(actor, id, rowVersion, (request, now) =>
        {
            request.Start(actor, now);
            Notify([request.RequesterId], request, "is in progress", now);
            return Task.CompletedTask;
        }, cancellationToken);

    public Task CompleteAsync(Actor actor, Guid id, byte[] rowVersion, CancellationToken cancellationToken) =>
        ChangeAsync(actor, id, rowVersion, (request, now) =>
        {
            request.Complete(actor, now);
            Notify([request.RequesterId], request, "is complete", now);
            return Task.CompletedTask;
        }, cancellationToken);

    private async Task ChangeAsync(
        Actor actor, Guid id, byte[] rowVersion, Func<Request, DateTimeOffset, Task> change, CancellationToken cancellationToken)
    {
        var request = await store.FindRequestAsync(id, actor, cancellationToken);
        if (request is null)
        {
            // A request leaves an approver's view once a colleague decides it. Someone who still has it open
            // needs to hear that it changed, not that it never existed.
            throw await store.WasDecidedByAnotherAsync(id, actor, cancellationToken)
                ? ConflictException.Stale()
                : new NotFoundException();
        }

        // BR-15. Saving checks again, which catches a change made between here and there.
        if (!request.RowVersion.AsSpan().SequenceEqual(rowVersion))
        {
            throw ConflictException.Stale();
        }

        await change(request, clock.GetUtcNow());
        await store.SaveAsync(cancellationToken);
    }

    private async Task NotifyCurrentApproversAsync(Request request, string what, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (request.CurrentStep is { } step)
        {
            Notify(await users.ApproversAsync(step.ApproverRole, request.RequesterId, cancellationToken), request, what, now);
        }
    }

    private void Notify(IEnumerable<Guid> userIds, Request request, string what, DateTimeOffset now)
    {
        foreach (var userId in userIds)
        {
            store.Add(new Notification(userId, request.Id, $"{request.Type.Name} #{request.Number} {what}.", now));
        }
    }

    private static InvalidInputException Invalid(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] });
}
