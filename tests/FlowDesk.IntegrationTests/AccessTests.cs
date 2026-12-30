using System.Net;
using System.Net.Http.Json;
using FlowDesk.Application.Accounts;
using FlowDesk.Application.Common;
using FlowDesk.Application.Requests;
using FlowDesk.Domain.Requests;
using FlowDesk.Infrastructure.Persistence;
using FlowDesk.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FlowDesk.IntegrationTests;

public class AccessTests(FlowDeskApp app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Each_role_sees_a_request_only_when_it_concerns_them()
    {
        var type = await app.CreateTypeAsync("Manager", "HRLead");
        using var owner = await app.SignInAsync("requester");
        using var otherRequester = await app.SignInAsync("requester2");
        using var manager = await app.SignInAsync("manager");
        using var otherManager = await app.SignInAsync("manager2");
        using var hrLead = await app.SignInAsync("hrlead");
        using var agent = await app.SignInAsync("agent.hr");
        using var otherAgent = await app.SignInAsync("agent.it");
        using var admin = await app.SignInAsync("admin");

        async Task SeenBy(Guid id, params HttpClient[] expected)
        {
            foreach (var client in new[] { owner, otherRequester, manager, otherManager, hrLead, agent, otherAgent, admin })
            {
                var canSee = expected.Contains(client);
                Assert.Equal(canSee ? HttpStatusCode.OK : HttpStatusCode.NotFound, await client.StatusOfAsync(id));
                Assert.Equal(canSee, (await ListAsync(client, $"typeId={type.Id}")).Items.Any(r => r.Id == id));
            }
        }

        var request = await owner.CreateDraftAsync(type.Id);
        await SeenBy(request.Id, owner, admin);

        request = await owner.DoAsync(request, "submit");
        await SeenBy(request.Id, owner, manager, otherManager, admin);

        request = await manager.DoAsync(request, "approve");
        await SeenBy(request.Id, owner, manager, hrLead, admin);

        request = await hrLead.DoAsync(request, "approve");
        await SeenBy(request.Id, owner, manager, hrLead, admin);

        var agents = await admin.GetFromJsonAsync<PagedResult<AgentDto>>("/api/agents", Workflow.Json, Cancellation);
        request = await admin.DoAsync(request, "assign", new { assigneeId = agents!.Items.Single(a => a.DisplayName == "Avery HR Agent").Id });
        await SeenBy(request.Id, owner, manager, hrLead, agent, admin);
    }

    [Fact]
    public async Task Acting_on_an_invisible_request_looks_the_same_as_a_missing_one()
    {
        var type = await app.CreateTypeAsync("Manager");
        using var owner = await app.SignInAsync("requester");
        using var stranger = await app.SignInAsync("requester2");
        var request = await owner.SubmitNewAsync(type.Id);

        foreach (var action in new[] { "submit", "approve", "reject", "start", "complete", "cancel" })
        {
            using var response = await stranger.TryAsync(request, action, new { comment = "x" });
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }

    [Fact]
    public async Task Inbox_shows_only_steps_the_user_can_decide_and_never_their_own()
    {
        var type = await app.CreateTypeAsync("Manager", "Finance");
        using var requester = await app.SignInAsync("requester");
        using var manager = await app.SignInAsync("manager");
        var waiting = await requester.SubmitNewAsync(type.Id);
        var decided = await manager.DoAsync(await requester.SubmitNewAsync(type.Id), "approve");
        var own = await manager.SubmitNewAsync(type.Id);

        var inbox = (await ListAsync(manager, $"view=Inbox&typeId={type.Id}")).Items.Select(r => r.Id).ToArray();
        var mine = (await ListAsync(manager, $"view=Mine&typeId={type.Id}")).Items.Select(r => r.Id).ToArray();

        Assert.Equal([waiting.Id], inbox);
        Assert.Equal([own.Id], mine);
        Assert.DoesNotContain(decided.Id, inbox);
        Assert.Empty((await ListAsync(requester, $"view=Inbox&typeId={type.Id}")).Items);
    }

    [Fact]
    public async Task Only_admins_manage_templates_and_only_requesters_create_requests()
    {
        var type = await app.CreateTypeAsync("Manager");
        using var requester = await app.SignInAsync("requester");
        using var agent = await app.SignInAsync("agent.it");

        using var publish = await requester.PostWithTokenAsync($"/api/request-types/{type.Id}/versions", Workflow.Template("Manager"));
        Assert.Equal(HttpStatusCode.Forbidden, publish.StatusCode);
        using var create = await agent.PostWithTokenAsync(
            "/api/requests", new { typeId = type.Id, priority = "Low", payload = new { reason = "x" } });
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        using var agents = await requester.GetAsync("/api/agents", Cancellation);
        Assert.Equal(HttpStatusCode.Forbidden, agents.StatusCode);
    }

    [Fact]
    public async Task Lists_can_be_paged_sorted_and_filtered()
    {
        var type = await app.CreateTypeAsync("Manager");
        using var requester = await app.SignInAsync("requester");
        foreach (var priority in new[] { "Low", "Urgent", "Normal", "High" })
        {
            using var created = await requester.PostWithTokenAsync(
                "/api/requests", new { typeId = type.Id, priority, payload = new { } });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        }

        var sorted = await ListAsync(requester, $"typeId={type.Id}&sort=-priority");
        Assert.Equal([Priority.Urgent, Priority.High, Priority.Normal, Priority.Low], sorted.Items.Select(r => r.Priority));

        var page = await ListAsync(requester, $"typeId={type.Id}&sort=-priority&page=2&pageSize=3");
        Assert.Equal((4, Priority.Low), (page.TotalCount, Assert.Single(page.Items).Priority));

        Assert.Equal(2, (await ListAsync(requester, $"typeId={type.Id}&priority=Low&priority=High")).TotalCount);
        Assert.Equal(0, (await ListAsync(requester, $"typeId={type.Id}&status=Submitted")).TotalCount);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        Assert.Equal(4, (await ListAsync(requester, $"typeId={type.Id}&createdFrom={today.AddDays(-1):yyyy-MM-dd}&createdTo={today.AddDays(1):yyyy-MM-dd}")).TotalCount);
        Assert.Equal(0, (await ListAsync(requester, $"typeId={type.Id}&createdTo={today.AddDays(-2):yyyy-MM-dd}")).TotalCount);
    }

    [Theory]
    [InlineData("sort=requester", "sort")]
    [InlineData("pageSize=101", "pageSize")]
    [InlineData("page=0", "page")]
    [InlineData("status=Unknown", "status")]
    [InlineData("createdFrom=2027-02-01&createdTo=2027-01-01", "createdFrom")]
    public async Task Invalid_list_parameters_are_refused(string query, string field)
    {
        using var requester = await app.SignInAsync("requester");

        using var response = await requester.GetAsync($"/api/requests?{query}", Cancellation);

        Assert.Equal([field], await response.ErrorFieldsAsync());
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public async Task Database_and_domain_agree_on_the_overdue_boundary(long ticksFromDue, bool overdue)
    {
        var type = await app.CreateTypeAsync("Manager");
        using var requester = await app.SignInAsync("requester");
        var request = await requester.SubmitNewAsync(type.Id);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlowDeskDbContext>();
        var actor = (await scope.ServiceProvider.GetRequiredService<IUserDirectory>().FindActorAsync(request.Requester.Id, Cancellation))!;
        var queries = new RequestQueries(db, new FixedClock(request.DueAt!.Value.AddTicks(ticksFromDue)));

        var filter = new RequestFilter(RequestView.All, [], [], [type.Id], overdue, null, null, RequestSort.CreatedAt, false);
        var listed = Assert.Single((await queries.ListAsync(filter, new PageRequest(1, 10), actor, Cancellation)).Items);

        Assert.Equal(overdue, listed.IsOverdue);
        Assert.Equal(overdue, (await queries.FindAsync(request.Id, actor, Cancellation))!.IsOverdue);
    }

    private static async Task<PagedResult<RequestSummaryDto>> ListAsync(HttpClient client, string query) =>
        (await client.GetFromJsonAsync<PagedResult<RequestSummaryDto>>($"/api/requests?{query}", Workflow.Json, Cancellation))!;

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
