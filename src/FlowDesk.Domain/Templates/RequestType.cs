using FlowDesk.Domain.Common;

namespace FlowDesk.Domain.Templates;

/// <summary>A kind of request, such as "Laptop request", with every version of its template.</summary>
public sealed class RequestType
{
    public const int MaxNameLength = 100;

    private readonly List<WorkflowVersion> _versions = [];

    private RequestType()
    {
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = "";

    public bool Active { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public IReadOnlyCollection<WorkflowVersion> Versions => _versions;

    public WorkflowVersion CurrentVersion => _versions.MaxBy(v => v.Version)!;

    public static RequestType Create(string name, TemplateDefinition definition, DateTimeOffset now)
    {
        var errors = new ValidationErrors();
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > MaxNameLength)
        {
            errors.Add("name", $"Enter a name of up to {MaxNameLength} characters.");
        }

        WorkflowVersion.Check(definition, errors);
        errors.ThrowIfAny();

        var type = new RequestType { Id = Guid.CreateVersion7(), Name = name.Trim(), Active = true };
        type._versions.Add(WorkflowVersion.Create(type.Id, 1, definition, now));
        return type;
    }

    public WorkflowVersion Publish(TemplateDefinition definition, DateTimeOffset now)
    {
        var errors = new ValidationErrors();
        WorkflowVersion.Check(definition, errors);
        errors.ThrowIfAny();

        var version = WorkflowVersion.Create(Id, CurrentVersion.Version + 1, definition, now);
        _versions.Add(version);
        return version;
    }

    public void SetActive(bool active) => Active = active;

    public void EnsureActive()
    {
        if (!Active)
        {
            throw new ConflictException("type-inactive", $"\"{Name}\" is not accepting requests.");
        }
    }
}
