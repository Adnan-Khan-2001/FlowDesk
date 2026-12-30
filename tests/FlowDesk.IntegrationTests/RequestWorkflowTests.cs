using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FlowDesk.Application.Common;
using FlowDesk.Application.Notifications;
using FlowDesk.Domain.Requests;
using FlowDesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FlowDesk.IntegrationTests;

public class RequestWorkflowTests(FlowDeskApp app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Request_goes_from_draft_to_completion_and_tells_the_right_people()
    {
        var type = await app.CreateTypeAsync("Manager", "Finance");
        using var requester = await app.SignInAsync("requester");
        using var manager = await app.SignInAsync("manager");
        using var finance = await app.SignInAsync("finance");
        using var admin = await app.SignInAsync("admin");
        using var agent = await app.SignInAsync("agent.it");

        var request = await requester.SubmitNewAsync(type.Id);
        Assert.Equal(RequestStatus.Submitted, request.Status);
        Assert.Equal(request.SubmittedAt!.Value.AddHours(24), request.DueAt);

        request = await manager.DoAsync(await manager.GetRequestAsync(request.Id), "approve", new { comment = "Fine by me" });
        Assert.Equal(RequestStatus.InReview, request.Status);
        request = await finance.DoAsync(await finance.GetRequestAsync(request.Id), "approve");
        Assert.Equal(RequestStatus.Approved, request.Status);

        request = await admin.DoAsync(await admin.GetRequestAsync(request.Id), "assign", new { assigneeId = await AgentIdAsync(admin, "Ash IT Agent") });
        request = await agent.DoAsync(await agent.GetRequestAsync(request.Id), "start");
        request = await agent.DoAsync(request, "complete");

        Assert.Equal(RequestStatus.Completed, request.Status);
        Assert.NotNull(request.CompletedAt);
        Assert.Equal(
            ["Created", "Submitted", "StepApproved", "StepApproved", "Approved", "Assigned", "Started", "Completed"],
            request.Timeline.Select(a => a.Action.ToString()));
        Assert.Equal("Fine by me", request.Steps[0].Comment);

        Assert.Equal(["is complete", "is in progress", "was approved"], await MessagesAsync(requester, request.Id));
        Assert.Equal(["is waiting for your approval"], await MessagesAsync(manager, request.Id));
        Assert.Equal(["is waiting for your approval"], await MessagesAsync(finance, request.Id));
        Assert.Equal(["is ready to assign"], await MessagesAsync(admin, request.Id));
        Assert.Equal(["was assigned to you"], await MessagesAsync(agent, request.Id));
    }

    [Fact]
    public async Task Submission_lists_invalid_fields_and_leaves_the_draft_unchanged()
    {
        var type = await app.CreateTypeAsync("Manager");
        using var requester = await app.SignInAsync("requester");
        var draft = await requester.CreateDraftAsync(type.Id, new { });

        using var response = await requester.TryAsync(draft, "submit");

        Assert.Equal(["payload.reason"], await response.ErrorFieldsAsync());
        Assert.Equal(RequestStatus.Draft, (await requester.GetRequestAsync(draft.Id)).Status);
    }

    [Fact]
    public async Task Draft_can_be_edited_and_a_submitted_request_cannot()
    {
        var type = await app.CreateTypeAsync("Manager");
        using var requester = await app.SignInAsync("requester");
        var draft = await requester.CreateDraftAsync(type.Id, new { });

        using var edit = await requester.PutWithTokenAsync(
            $"/api/requests/{draft.Id}", new { priority = "Urgent", payload = new { reason = "Now filled in" }, rowVersion = draft.RowVersion });
        var edited = await edit.ReadAsync<Application.Requests.RequestDetailDto>(HttpStatusCode.OK);
        Assert.Equal(Priority.Urgent, edited.Priority);

        var submitted = await requester.DoAsync(edited, "submit");
        using var late = await requester.PutWithTokenAsync(
            $"/api/requests/{draft.Id}", new { priority = "Low", payload = new { reason = "Too late" }, rowVersion = submitted.RowVersion });
        Assert.Equal("invalid-transition", await late.ConflictCodeAsync());
    }

    [Fact]
    public async Task New_template_version_leaves_submitted_requests_unchanged()
    {
        var type = await app.CreateTypeAsync("Manager");
        using var requester = await app.SignInAsync("requester");
        using var admin = await app.SignInAsync("admin");
        var submitted = await requester.SubmitNewAsync(type.Id);
        var draft = await requester.CreateDraftAsync(type.Id);

        using var publish = await admin.PostWithTokenAsync($"/api/request-types/{type.Id}/versions", new
        {
            dueHours = 1,
            formSchema = new { fields = new[] { new { key = "costCentre", label = "Cost centre", type = "text", required = true } } },
            steps = new[] { new { sequence = 1, approverRole = "HRLead" } },
        });
        Assert.Equal(HttpStatusCode.Created, publish.StatusCode);

        var after = await requester.GetRequestAsync(submitted.Id);
        Assert.Equal(1, after.Version);
        Assert.Equal("reason", Assert.Single(after.FormSchema.Fields).Key);
        Assert.Equal("Manager", Assert.Single(after.Steps).ApproverRole.ToString());
        Assert.Equal(submitted.DueAt, after.DueAt);

        // The draft is checked against the new form, so its old answer no longer fits.
        using var submit = await requester.TryAsync(draft, "submit");
        Assert.Equal(["payload.costCentre", "payload.reason"], await submit.ErrorFieldsAsync());
    }

    [Fact]
    public async Task Manager_cannot_approve_their_own_request()
    {
        var type = await app.CreateTypeAsync("Manager");
        using var manager = await app.SignInAsync("manager");
        using var otherManager = await app.SignInAsync("manager2");
        var own = await manager.SubmitNewAsync(type.Id);

        using var refused = await manager.TryAsync(own, "approve");
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);

        var approved = await otherManager.DoAsync(await otherManager.GetRequestAsync(own.Id), "approve");
        Assert.Equal(RequestStatus.Approved, approved.Status);
    }

    [Fact]
    public async Task Request_that_only_its_requester_could_approve_is_refused()
    {
        var type = await app.CreateTypeAsync("ITLead");
        await using (var scope = app.Services.CreateAsyncScope())
        {
            // The only IT lead also becomes a requester for this test.
            var db = scope.ServiceProvider.GetRequiredService<FlowDeskDbContext>();
            var userId = await db.Users.Where(u => u.UserName == "itlead@flowdesk.example").Select(u => u.Id).SingleAsync(Cancellation);
            var roleId = await db.Roles.Where(r => r.Name == "Requester").Select(r => r.Id).SingleAsync(Cancellation);
            db.UserRoles.Add(new() { UserId = userId, RoleId = roleId });
            await db.SaveChangesAsync(Cancellation);
        }

        using var itLead = await app.SignInAsync("itlead");
        var draft = await itLead.CreateDraftAsync(type.Id);

        using var response = await itLead.TryAsync(draft, "submit");

        Assert.Equal("no-eligible-approver", await response.ConflictCodeAsync());
    }

    [Fact]
    public async Task Rejection_needs_a_reason_and_ends_the_request()
    {
        var type = await app.CreateTypeAsync("Manager", "Finance");
        using var requester = await app.SignInAsync("requester");
        using var manager = await app.SignInAsync("manager");
        var request = await requester.SubmitNewAsync(type.Id);

        using var noReason = await manager.TryAsync(request, "reject", new { comment = " " });
        Assert.Equal(["comment"], await noReason.ErrorFieldsAsync());

        var rejected = await manager.DoAsync(request, "reject", new { comment = "Not this quarter" });
        Assert.Equal(RequestStatus.Rejected, rejected.Status);
        using var approve = await manager.TryAsync(rejected, "approve");
        Assert.Equal("invalid-transition", await approve.ConflictCodeAsync());
        Assert.Equal(["was rejected"], await MessagesAsync(requester, request.Id));
    }

    [Fact]
    public async Task Requester_can_cancel_only_before_the_first_approval()
    {
        var type = await app.CreateTypeAsync("Manager", "Finance");
        using var requester = await app.SignInAsync("requester");
        using var manager = await app.SignInAsync("manager");

        var early = await requester.SubmitNewAsync(type.Id);
        Assert.Equal(RequestStatus.Cancelled, (await requester.DoAsync(early, "cancel")).Status);

        var late = await requester.SubmitNewAsync(type.Id);
        late = await manager.DoAsync(late, "approve");
        using var refused = await requester.TryAsync(late, "cancel");
        Assert.Equal("invalid-transition", await refused.ConflictCodeAsync());
    }

    [Fact]
    public async Task Assignment_needs_approval_first_and_a_real_agent()
    {
        var type = await app.CreateTypeAsync("Manager");
        using var requester = await app.SignInAsync("requester");
        using var manager = await app.SignInAsync("manager");
        using var admin = await app.SignInAsync("admin");
        var agentId = await AgentIdAsync(admin, "Ash IT Agent");
        var request = await requester.SubmitNewAsync(type.Id);

        using var tooEarly = await admin.TryAsync(request, "assign", new { assigneeId = agentId });
        Assert.Equal("invalid-transition", await tooEarly.ConflictCodeAsync());

        request = await manager.DoAsync(request, "approve");
        using var notAgent = await admin.TryAsync(request, "assign", new { assigneeId = request.Requester.Id });
        Assert.Equal(["assigneeId"], await notAgent.ErrorFieldsAsync());
        using var notAdmin = await manager.TryAsync(request, "assign", new { assigneeId = agentId });
        Assert.Equal(HttpStatusCode.Forbidden, notAdmin.StatusCode);
    }

    [Fact]
    public async Task Agent_cannot_complete_before_starting()
    {
        var type = await app.CreateTypeAsync("Manager");
        using var requester = await app.SignInAsync("requester");
        using var manager = await app.SignInAsync("manager");
        using var admin = await app.SignInAsync("admin");
        using var agent = await app.SignInAsync("agent.it");
        var request = await manager.DoAsync(await requester.SubmitNewAsync(type.Id), "approve");
        request = await admin.DoAsync(request, "assign", new { assigneeId = await AgentIdAsync(admin, "Ash IT Agent") });

        using var response = await agent.TryAsync(request, "complete");

        Assert.Equal("invalid-transition", await response.ConflictCodeAsync());
    }

    [Fact]
    public async Task Notification_can_be_marked_read_only_by_its_owner()
    {
        var type = await app.CreateTypeAsync("Manager");
        using var requester = await app.SignInAsync("requester");
        using var manager = await app.SignInAsync("manager");
        var request = await requester.SubmitNewAsync(type.Id);
        var notification = (await NotificationsAsync(manager, unreadOnly: true)).First(n => n.RequestId == request.Id);

        using var stranger = await requester.PostWithTokenAsync($"/api/notifications/{notification.Id}/read");
        Assert.Equal(HttpStatusCode.NotFound, stranger.StatusCode);
        using var owner = await manager.PostWithTokenAsync($"/api/notifications/{notification.Id}/read");
        Assert.Equal(HttpStatusCode.NoContent, owner.StatusCode);
        Assert.DoesNotContain(await NotificationsAsync(manager, unreadOnly: true), n => n.Id == notification.Id);
    }

    private static async Task<Guid> AgentIdAsync(HttpClient admin, string displayName)
    {
        var agents = await admin.GetFromJsonAsync<JsonElement>("/api/agents", Cancellation);
        return agents.GetProperty("items").EnumerateArray()
            .Single(a => a.GetProperty("displayName").GetString() == displayName).GetProperty("id").GetGuid();
    }

    private static async Task<IReadOnlyList<NotificationDto>> NotificationsAsync(HttpClient client, bool unreadOnly = false) =>
        (await client.GetFromJsonAsync<PagedResult<NotificationDto>>(
            $"/api/notifications?pageSize=100&unreadOnly={unreadOnly}", Workflow.Json, Cancellation))!.Items;

    private static async Task<string[]> MessagesAsync(HttpClient client, Guid requestId) =>
        [.. (await NotificationsAsync(client)).Where(n => n.RequestId == requestId)
            .Select(n => n.Message[(n.Message.IndexOf('#') + 1)..].Split(' ', 2)[1].TrimEnd('.')).Order()];
}
