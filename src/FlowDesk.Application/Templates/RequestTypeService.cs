using FlowDesk.Application.Common;
using FlowDesk.Domain.Approvals;
using FlowDesk.Domain.Common;
using FlowDesk.Domain.Templates;

namespace FlowDesk.Application.Templates;

public sealed record StepDto(int Sequence, ApproverRole ApproverRole);

public sealed record RequestTypeDto(
    Guid Id, string Name, bool Active, int Version, int DueHours, FormSchema FormSchema, IReadOnlyList<StepDto> Steps);

public interface IRequestTypeQueries
{
    Task<PagedResult<RequestTypeDto>> ListAsync(bool includeInactive, PageRequest page, CancellationToken cancellationToken);
}

public sealed class RequestTypeService(IWorkflowStore store, TimeProvider clock)
{
    public async Task<RequestTypeDto> CreateAsync(string name, TemplateDefinition definition, CancellationToken cancellationToken)
    {
        var type = RequestType.Create(name, definition, clock.GetUtcNow());
        if (await store.TypeNameExistsAsync(type.Name, cancellationToken))
        {
            var errors = new ValidationErrors();
            errors.Add("name", "Another request type already uses this name.");
            errors.ThrowIfAny();
        }

        store.Add(type);
        await store.SaveAsync(cancellationToken);
        return ToDto(type);
    }

    public async Task<RequestTypeDto> PublishAsync(Guid id, TemplateDefinition definition, CancellationToken cancellationToken)
    {
        var type = await store.FindTypeAsync(id, cancellationToken) ?? throw new NotFoundException();
        type.Publish(definition, clock.GetUtcNow());
        await store.SaveAsync(cancellationToken);
        return ToDto(type);
    }

    public async Task<RequestTypeDto> SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken)
    {
        var type = await store.FindTypeAsync(id, cancellationToken) ?? throw new NotFoundException();
        type.SetActive(active);
        await store.SaveAsync(cancellationToken);
        return ToDto(type);
    }

    public static RequestTypeDto ToDto(RequestType type)
    {
        var version = type.CurrentVersion;
        return new RequestTypeDto(
            type.Id,
            type.Name,
            type.Active,
            version.Version,
            version.DueHours,
            version.Form,
            [.. version.Steps.OrderBy(s => s.Sequence).Select(s => new StepDto(s.Sequence, s.ApproverRole))]);
    }
}
