using FlowDesk.Application.Accounts;
using FlowDesk.Domain.Approvals;
using FlowDesk.Domain.Requests;
using FlowDesk.Domain.Templates;
using FlowDesk.Infrastructure.Identity;
using FlowDesk.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FlowDesk.Infrastructure.Seeding;

/// <summary>Creates the application roles, synthetic demo accounts, request types and sample requests. Safe to run more than once.</summary>
internal sealed class DemoSeeder(
    FlowDeskDbContext db,
    UserManager<AppUser> users,
    RoleManager<IdentityRole<Guid>> roles,
    SampleRequests samples,
    TimeProvider clock)
{
    private sealed record DemoUser(string UserName, string DisplayName, string[] Roles, ApproverRole[] ApproverRoles);

    // Two people hold the Manager role so that a manager's own request can still be approved.
    private static readonly DemoUser[] DemoUsers =
    [
        new("requester@flowdesk.example", "Riley Requester", [AppRoles.Requester], []),
        new("requester2@flowdesk.example", "Robin Requester", [AppRoles.Requester], []),
        new("manager@flowdesk.example", "Morgan Manager", [AppRoles.Requester, AppRoles.Approver], [ApproverRole.Manager]),
        new("manager2@flowdesk.example", "Marley Manager", [AppRoles.Requester, AppRoles.Approver], [ApproverRole.Manager]),
        new("itlead@flowdesk.example", "Indy IT Lead", [AppRoles.Approver], [ApproverRole.ITLead]),
        new("hrlead@flowdesk.example", "Harper HR Lead", [AppRoles.Approver], [ApproverRole.HRLead]),
        new("procurement@flowdesk.example", "Parker Procurement Lead", [AppRoles.Approver], [ApproverRole.ProcurementLead]),
        new("finance@flowdesk.example", "Finley Finance", [AppRoles.Approver], [ApproverRole.Finance]),
        new("agent.it@flowdesk.example", "Ash IT Agent", [AppRoles.Agent], []),
        new("agent.hr@flowdesk.example", "Avery HR Agent", [AppRoles.Agent], []),
        new("admin@flowdesk.example", "Alex Admin", [AppRoles.Admin], []),
    ];

    private static readonly (string Name, TemplateDefinition Definition)[] DemoTemplates =
    [
        ("Laptop request", new TemplateDefinition(
            new FormSchema(
            [
                new("model", "Model", FieldType.Select, Required: true, Options: ["Standard", "Developer"]),
                new("justification", "Business reason", FieldType.TextArea, Required: true, MaxLength: 500),
                new("neededBy", "Needed by", FieldType.Date),
            ]),
            DueHours: 72,
            [new(1, ApproverRole.Manager)])),
        ("Employment letter", new TemplateDefinition(
            new FormSchema(
            [
                new("purpose", "Purpose of the letter", FieldType.Text, Required: true, MaxLength: 200),
                new("includeSalary", "Include salary details", FieldType.Checkbox),
            ]),
            DueHours: 48,
            [new(1, ApproverRole.HRLead)])),
        ("Equipment purchase", new TemplateDefinition(
            new FormSchema(
            [
                new("item", "Item", FieldType.Text, Required: true, MaxLength: 200),
                new("amount", "Estimated cost", FieldType.Number, Required: true, Min: 1, Max: 100000),
                new("supplier", "Preferred supplier", FieldType.Text, MaxLength: 200),
            ]),
            DueHours: 120,
            [new(1, ApproverRole.Manager), new(2, ApproverRole.Finance), new(3, ApproverRole.ProcurementLead)])),
    ];

    public Task SeedAsync(string demoPassword, CancellationToken cancellationToken) =>
        RunAsync(demoPassword, deleteFirst: false, cancellationToken);

    /// <summary>Deletes every request, template and notification, unlocks the accounts and seeds again.</summary>
    public Task ResetAsync(string demoPassword, CancellationToken cancellationToken) =>
        RunAsync(demoPassword, deleteFirst: true, cancellationToken);

    private async Task RunAsync(string demoPassword, bool deleteFirst, CancellationToken cancellationToken)
    {
        // The retrying execution strategy requires user transactions to run inside it.
        await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            if (deleteFirst)
            {
                await DeleteWorkflowDataAsync(cancellationToken);
            }

            foreach (var role in AppRoles.All)
            {
                if (!await roles.RoleExistsAsync(role))
                {
                    EnsureSucceeded(await roles.CreateAsync(new IdentityRole<Guid>(role)), role);
                }
            }

            foreach (var demo in DemoUsers)
            {
                if (await users.FindByNameAsync(demo.UserName) is not null)
                {
                    continue;
                }

                var user = new AppUser
                {
                    UserName = demo.UserName,
                    Email = demo.UserName,
                    EmailConfirmed = true,
                    DisplayName = demo.DisplayName,
                };
                foreach (var approverRole in demo.ApproverRoles)
                {
                    user.ApproverRoles.Add(new UserApproverRole { ApproverRole = approverRole });
                }

                EnsureSucceeded(await users.CreateAsync(user, demoPassword), demo.UserName);
                EnsureSucceeded(await users.AddToRolesAsync(user, demo.Roles), demo.UserName);
            }

            foreach (var (name, definition) in DemoTemplates)
            {
                if (!await db.RequestTypes.AnyAsync(t => t.Name == name, cancellationToken))
                {
                    db.RequestTypes.Add(RequestType.Create(name, definition, clock.GetUtcNow()));
                }
            }

            await db.SaveChangesAsync(cancellationToken);
            await samples.AddAsync(clock.GetUtcNow(), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
    }

    private async Task DeleteWorkflowDataAsync(CancellationToken cancellationToken)
    {
        // Foreign keys do not cascade, so rows go before the rows they refer to.
        await db.Notifications.ExecuteDeleteAsync(cancellationToken);
        await db.Set<Approval>().ExecuteDeleteAsync(cancellationToken);
        await db.Set<Activity>().ExecuteDeleteAsync(cancellationToken);
        await db.Requests.ExecuteDeleteAsync(cancellationToken);
        await db.Set<WorkflowStep>().ExecuteDeleteAsync(cancellationToken);
        await db.Set<WorkflowVersion>().ExecuteDeleteAsync(cancellationToken);
        await db.RequestTypes.ExecuteDeleteAsync(cancellationToken);
        await db.Users.ExecuteUpdateAsync(
            user => user.SetProperty(u => u.LockoutEnd, (DateTimeOffset?)null).SetProperty(u => u.AccessFailedCount, 0),
            cancellationToken);
    }

    private static void EnsureSucceeded(IdentityResult result, string subject)
    {
        if (!result.Succeeded)
        {
            var reasons = string.Join(" ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Could not seed '{subject}'. {reasons}");
        }
    }
}
