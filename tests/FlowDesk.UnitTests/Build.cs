using System.Text.Json;
using FlowDesk.Domain.Approvals;
using FlowDesk.Domain.Common;
using FlowDesk.Domain.Requests;
using FlowDesk.Domain.Templates;

namespace FlowDesk.UnitTests;

/// <summary>Short ways to create test objects through the real domain methods.</summary>
internal static class Build
{
    public static readonly DateTimeOffset Start = new(2027, 1, 4, 9, 0, 0, TimeSpan.Zero);
    public static readonly Guid RequesterId = Guid.NewGuid();
    public static readonly Actor Manager = Approver(ApproverRole.Manager);
    public static readonly Actor Finance = Approver(ApproverRole.Finance);
    public static readonly Actor Admin = new(Guid.NewGuid(), IsAdmin: true, IsAgent: false, IsApprover: false, new HashSet<ApproverRole>());
    public static readonly Actor Agent = new(Guid.NewGuid(), IsAdmin: false, IsAgent: true, IsApprover: false, new HashSet<ApproverRole>());
    public static readonly IReadOnlySet<ApproverRole> AllRoles = Enum.GetValues<ApproverRole>().ToHashSet();

    public static Actor Approver(params ApproverRole[] roles) =>
        new(Guid.NewGuid(), IsAdmin: false, IsAgent: false, IsApprover: true, roles.ToHashSet());

    public static TemplateDefinition Definition(params ApproverRole[] steps) => new(
        new FormSchema([new FormField("reason", "Reason", FieldType.Text, Required: true, MaxLength: 20)]),
        DueHours: 24,
        [.. steps.Select((role, i) => new StepDefinition(i + 1, role))]);

    public static RequestType Type(params ApproverRole[] steps) => RequestType.Create("Test type", Definition(steps), Start);

    public static Dictionary<string, JsonElement> Answers(object answers) =>
        JsonSerializer.SerializeToElement(answers).Deserialize<Dictionary<string, JsonElement>>()!;

    public static Request Draft(RequestType? type = null) =>
        Request.CreateDraft(type ?? Type(ApproverRole.Manager), RequesterId, Priority.Normal, Answers(new { reason = "Needed" }), Start);

    /// <summary>A single-step request taken to the given status.</summary>
    public static Request InStatus(RequestStatus status)
    {
        if (status == RequestStatus.InReview)
        {
            var twoSteps = Draft(Type(ApproverRole.Manager, ApproverRole.Finance));
            twoSteps.Submit(RequesterId, AllRoles, Start);
            twoSteps.Approve(Manager, null, Start);
            return twoSteps;
        }

        var request = Draft();
        if (status == RequestStatus.Draft)
        {
            return request;
        }

        if (status == RequestStatus.Cancelled)
        {
            request.Cancel(RequesterId, Start);
            return request;
        }

        request.Submit(RequesterId, AllRoles, Start);
        if (status == RequestStatus.Submitted)
        {
            return request;
        }

        if (status == RequestStatus.Rejected)
        {
            request.Reject(Manager, "No budget", Start);
            return request;
        }

        request.Approve(Manager, null, Start);
        request.Assign(Admin, Agent.Id, Start);
        if (status is RequestStatus.InProgress or RequestStatus.Completed)
        {
            request.Start(Agent, Start);
        }

        if (status == RequestStatus.Completed)
        {
            request.Complete(Agent, Start);
        }

        return request;
    }
}
