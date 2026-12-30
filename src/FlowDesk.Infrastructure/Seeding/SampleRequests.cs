using System.Text.Json;
using FlowDesk.Application.Accounts;
using FlowDesk.Application.Common;
using FlowDesk.Application.Requests;
using FlowDesk.Domain.Approvals;
using FlowDesk.Domain.Common;
using FlowDesk.Domain.Requests;
using FlowDesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowDesk.Infrastructure.Seeding;

/// <summary>
/// Thirty synthetic requests covering every status, created over the past eight weeks. They go through the real use
/// cases with an adjustable clock, so their history, approvals and notifications follow the same rules as any other.
/// </summary>
internal sealed class SampleRequests(FlowDeskDbContext db, IWorkflowStore store, IUserDirectory users)
{
    public const int Count = 30;

    private const string Laptop = "Laptop request";
    private const string Letter = "Employment letter";
    private const string Equipment = "Equipment purchase";

    private readonly SampleClock _clock = new();
    private readonly Dictionary<string, Actor> _actors = [];

    /// <param name="DaysAgo">When the request was created. At least three once work has moved past submission.</param>
    /// <param name="Steps">How many approvals an in-review request has received.</param>
    /// <param name="WorkHours">Time from starting to completing.</param>
    private sealed record Sample(
        int DaysAgo, string Type, string Requester, Priority Priority, object Payload, RequestStatus Status, int Steps = 1, int WorkHours = 0);

    private static readonly Sample[] Samples =
    [
        new(56, Laptop, "requester", Priority.Normal, new { model = "Standard", justification = "New starter in the support team." }, RequestStatus.Completed, WorkHours: 20),
        new(51, Letter, "requester2", Priority.Normal, new { purpose = "Bank account application", includeSalary = true }, RequestStatus.Completed, WorkHours: 4),
        new(48, Equipment, "requester", Priority.Low, new { item = "Espresso machine", amount = 1200 }, RequestStatus.Rejected),
        new(45, Equipment, "requester", Priority.High, new { item = "Conference room display", amount = 1850, supplier = "Example Displays" }, RequestStatus.Completed, WorkHours: 52),
        new(41, Laptop, "requester2", Priority.Low, new { model = "Standard", justification = "Spare laptop for travel." }, RequestStatus.Cancelled),
        new(38, Laptop, "manager", Priority.High, new { model = "Developer", justification = "Current laptop overheats during builds." }, RequestStatus.Completed, WorkHours: 30),
        new(33, Letter, "requester", Priority.Urgent, new { purpose = "Visa application", includeSalary = false }, RequestStatus.Completed, WorkHours: 2),
        new(27, Equipment, "requester2", Priority.Normal, new { item = "Standing desk", amount = 450 }, RequestStatus.Completed, WorkHours: 75),
        new(24, Laptop, "requester", Priority.Normal, new { model = "Developer", justification = "Would like a newer model." }, RequestStatus.Rejected),
        new(20, Laptop, "requester2", Priority.Normal, new { model = "Standard", justification = "Battery no longer holds a charge." }, RequestStatus.Completed, WorkHours: 26),
        new(17, Letter, "requester2", Priority.Low, new { purpose = "Rental agreement", includeSalary = true }, RequestStatus.Cancelled),
        new(14, Letter, "manager2", Priority.Normal, new { purpose = "Mortgage application", includeSalary = true }, RequestStatus.Completed, WorkHours: 9),
        new(12, Equipment, "requester", Priority.High, new { item = "Label printer", amount = 320, supplier = "Example Office Supplies" }, RequestStatus.InProgress),
        new(10, Equipment, "requester2", Priority.Normal, new { item = "Noise-cancelling headsets", amount = 890 }, RequestStatus.InReview, Steps: 2),
        new(9, Laptop, "requester", Priority.High, new { model = "Developer", justification = "Needed for a new project." }, RequestStatus.Approved),
        new(8, Laptop, "requester2", Priority.Urgent, new { model = "Standard", justification = "Screen is broken." }, RequestStatus.InProgress),
        new(7, Laptop, "requester", Priority.Low, new { model = "Standard" }, RequestStatus.Draft),
        new(6, Laptop, "requester2", Priority.Normal, new { model = "Developer", justification = "Moving to the development team." }, RequestStatus.Submitted),
        new(5, Letter, "requester", Priority.High, new { purpose = "Embassy appointment", includeSalary = true }, RequestStatus.InProgress),
        new(4, Equipment, "manager", Priority.Normal, new { item = "Whiteboard", amount = 210 }, RequestStatus.InProgress),
        new(4, Equipment, "requester", Priority.Normal, new { item = "Document scanner", amount = 640 }, RequestStatus.Approved),
        new(4, Equipment, "requester2", Priority.High, new { item = "Ergonomic chairs", amount = 2400, supplier = "Example Furniture" }, RequestStatus.InReview),
        new(3, Letter, "requester2", Priority.Normal, new { purpose = "School registration", includeSalary = false }, RequestStatus.Approved),
        new(3, Equipment, "requester", Priority.Low, new { item = "Desk lamps", amount = 150 }, RequestStatus.InReview),
        new(2, Laptop, "manager2", Priority.Normal, new { model = "Standard", justification = "Replacement for a five-year-old laptop." }, RequestStatus.Submitted),
        new(2, Equipment, "requester2", Priority.Normal, new { item = "Projector" }, RequestStatus.Draft),
        new(1, Letter, "requester", Priority.Normal, new { purpose = "Gym membership discount", includeSalary = false }, RequestStatus.Submitted),
        new(1, Equipment, "requester2", Priority.High, new { item = "Network switch", amount = 780 }, RequestStatus.Submitted),
        new(1, Laptop, "requester", Priority.Urgent, new { model = "Developer", justification = "Laptop was damaged in transit." }, RequestStatus.Submitted),
        new(1, Letter, "requester2", Priority.Low, new { }, RequestStatus.Draft),
    ];

    /// <summary>Adds the samples unless the database already holds at least as many requests.</summary>
    public async Task AddAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await db.Requests.CountAsync(cancellationToken) >= Count)
        {
            return;
        }

        var types = await db.RequestTypes.ToDictionaryAsync(t => t.Name, t => t.Id, cancellationToken);
        var service = new RequestService(store, users, _clock);
        var today = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        for (var i = 0; i < Samples.Length; i++)
        {
            _clock.Now = today.AddDays(-Samples[i].DaysAgo).AddHours(8 + (i % 7));
            await AddAsync(service, Samples[i], types[Samples[i].Type], cancellationToken);
        }

        // Older notifications have been read, as they would have been in daily use.
        foreach (var notification in db.ChangeTracker.Entries<Notification>().Select(e => e.Entity))
        {
            if (notification.CreatedAt < today.AddDays(-3))
            {
                notification.MarkRead(notification.CreatedAt.AddHours(1));
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task AddAsync(RequestService service, Sample sample, Guid typeId, CancellationToken cancellationToken)
    {
        var requester = await ActorAsync(sample.Requester, cancellationToken);
        var payload = JsonSerializer.SerializeToElement(sample.Payload).Deserialize<Dictionary<string, JsonElement>>()!;
        var id = await service.CreateDraftAsync(requester, typeId, sample.Priority, payload, cancellationToken);
        var request = (await db.Requests.FindAsync([id], cancellationToken))!;
        if (sample.Status == RequestStatus.Draft)
        {
            return;
        }

        _clock.Advance(minutes: 20);
        await service.SubmitAsync(requester, id, request.RowVersion, cancellationToken);
        if (sample.Status == RequestStatus.Submitted)
        {
            return;
        }

        if (sample.Status == RequestStatus.Cancelled)
        {
            _clock.Advance(minutes: 180);
            await service.CancelAsync(requester, id, request.RowVersion, cancellationToken);
            return;
        }

        for (var approved = 0; request.CurrentStep is { } step; approved++)
        {
            if (sample.Status == RequestStatus.InReview && approved == sample.Steps)
            {
                return;
            }

            _clock.Advance(minutes: 290);
            var approver = await ActorAsync(ApproverFor(step.ApproverRole, sample.Requester), cancellationToken);
            if (sample.Status == RequestStatus.Rejected)
            {
                await service.RejectAsync(approver, id, request.RowVersion, "Not in this quarter's budget.", cancellationToken);
                return;
            }

            await service.ApproveAsync(approver, id, request.RowVersion, null, cancellationToken);
        }

        if (sample.Status == RequestStatus.Approved)
        {
            return;
        }

        var agent = await ActorAsync(sample.Type == Letter ? "agent.hr" : "agent.it", cancellationToken);
        _clock.Advance(minutes: 95);
        await service.AssignAsync(await ActorAsync("admin", cancellationToken), id, request.RowVersion, agent.Id, cancellationToken);
        _clock.Advance(minutes: 130);
        await service.StartAsync(agent, id, request.RowVersion, cancellationToken);
        if (sample.Status == RequestStatus.Completed)
        {
            _clock.Advance(minutes: sample.WorkHours * 60);
            await service.CompleteAsync(agent, id, request.RowVersion, cancellationToken);
        }
    }

    private static string ApproverFor(ApproverRole role, string requester) => role switch
    {
        ApproverRole.Manager => requester == "manager" ? "manager2" : "manager",
        ApproverRole.ITLead => "itlead",
        ApproverRole.HRLead => "hrlead",
        ApproverRole.ProcurementLead => "procurement",
        ApproverRole.Finance => "finance",
        _ => throw new ArgumentOutOfRangeException(nameof(role)),
    };

    private async Task<Actor> ActorAsync(string name, CancellationToken cancellationToken)
    {
        if (!_actors.TryGetValue(name, out var actor))
        {
            var id = await db.Users.Where(u => u.UserName == $"{name}@flowdesk.example").Select(u => u.Id).SingleAsync(cancellationToken);
            _actors[name] = actor = (await users.FindActorAsync(id, cancellationToken))!;
        }

        return actor;
    }

    private sealed class SampleClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }

        public void Advance(int minutes) => Now = Now.AddMinutes(minutes);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
