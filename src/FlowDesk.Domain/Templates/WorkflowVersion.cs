using FlowDesk.Domain.Approvals;
using FlowDesk.Domain.Common;

namespace FlowDesk.Domain.Templates;

public sealed record StepDefinition(int Sequence, ApproverRole ApproverRole);

public sealed record TemplateDefinition(FormSchema Form, int DueHours, IReadOnlyList<StepDefinition> Steps);

/// <summary>One published edition of a template. It never changes after it is created (ADR-001).</summary>
public sealed class WorkflowVersion
{
    public const int MaxDueHours = 8760;
    public const int MaxSteps = 10;

    private readonly List<WorkflowStep> _steps = [];

    private WorkflowVersion()
    {
    }

    public Guid Id { get; private set; }

    public Guid RequestTypeId { get; private set; }

    public int Version { get; private set; }

    public string FormSchemaJson { get; private set; } = "";

    public int DueHours { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<WorkflowStep> Steps => _steps;

    public FormSchema Form => FormSchema.Parse(FormSchemaJson);

    public WorkflowStep FirstStep => _steps.MinBy(s => s.Sequence)!;

    public WorkflowStep? StepAfter(int sequence) =>
        _steps.Where(s => s.Sequence > sequence).MinBy(s => s.Sequence);

    internal static WorkflowVersion Create(Guid requestTypeId, int version, TemplateDefinition definition, DateTimeOffset now)
    {
        var created = new WorkflowVersion
        {
            Id = Guid.CreateVersion7(),
            RequestTypeId = requestTypeId,
            Version = version,
            FormSchemaJson = definition.Form.ToJson(),
            DueHours = definition.DueHours,
            CreatedAt = now,
        };
        created._steps.AddRange(definition.Steps.Select(s => new WorkflowStep(created.Id, s.Sequence, s.ApproverRole)));
        return created;
    }

    internal static void Check(TemplateDefinition definition, ValidationErrors errors)
    {
        definition.Form.CheckDefinition(errors);

        if (definition.DueHours is < 1 or > MaxDueHours)
        {
            errors.Add("dueHours", $"Enter a number of hours from 1 to {MaxDueHours}.");
        }

        if (definition.Steps.Count is 0 or > MaxSteps)
        {
            errors.Add("steps", $"Add between 1 and {MaxSteps} approval steps.");
        }

        if (definition.Steps.Any(s => s.Sequence < 1) || definition.Steps.DistinctBy(s => s.Sequence).Count() != definition.Steps.Count)
        {
            errors.Add("steps", "Each step needs its own sequence number, starting from 1.");
        }
    }
}

public sealed class WorkflowStep
{
    private WorkflowStep()
    {
    }

    internal WorkflowStep(Guid versionId, int sequence, ApproverRole approverRole)
    {
        Id = Guid.CreateVersion7();
        VersionId = versionId;
        Sequence = sequence;
        ApproverRole = approverRole;
    }

    public Guid Id { get; private set; }

    public Guid VersionId { get; private set; }

    public int Sequence { get; private set; }

    public ApproverRole ApproverRole { get; private set; }
}
