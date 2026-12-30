using FlowDesk.Domain.Common;
using FlowDesk.Domain.Requests;
using FlowDesk.Domain.Templates;

namespace FlowDesk.Application.Common;

/// <summary>Loads and saves the items a use case changes. Everything added or changed is saved together.</summary>
public interface IWorkflowStore
{
    /// <summary>Returns null when the request does not exist or the actor may not see it.</summary>
    Task<Request?> FindRequestAsync(Guid id, Actor actor, CancellationToken cancellationToken);

    /// <summary>True when someone else has already decided a step this actor could have decided.</summary>
    Task<bool> WasDecidedByAnotherAsync(Guid id, Actor actor, CancellationToken cancellationToken);

    Task<RequestType?> FindTypeAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> TypeNameExistsAsync(string name, CancellationToken cancellationToken);

    /// <summary>Returns null when the notification does not exist or belongs to someone else.</summary>
    Task<Notification?> FindNotificationAsync(Guid id, Guid userId, CancellationToken cancellationToken);

    void Add(Request request);

    void Add(RequestType type);

    void Add(Notification notification);

    /// <summary>Saves in one transaction. Throws a conflict when someone else changed the same item first.</summary>
    Task SaveAsync(CancellationToken cancellationToken);
}
