using System.Net.Http.Json;
using System.Text.Json;
using FlowDesk.Application.Accounts;
using FlowDesk.Application.Common;
using FlowDesk.Application.Dashboard;
using FlowDesk.Application.Requests;
using FlowDesk.Domain.Approvals;
using FlowDesk.Domain.Common;
using FlowDesk.Domain.Requests;
using FlowDesk.Domain.Templates;
using FlowDesk.Infrastructure.Persistence;
using FlowDesk.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FlowDesk.IntegrationTests;

public class DashboardTests(FlowDeskApp app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    // Other tests create requests today, so these dates select only the seeded samples.
    private string SampleDates => $"createdFrom={app.SeededOn.AddDays(-60):yyyy-MM-dd}&createdTo={app.SeededOn.AddDays(-1):yyyy-MM-dd}";

    [Fact]
    public async Task Totals_match_the_thirty_seeded_requests()
    {
        using var admin = await app.SignInAsync("admin");

        var dashboard = await DashboardAsync(admin, SampleDates);

        Assert.Equal((30, 15, 7), (dashboard.Total, dashboard.Open, dashboard.Overdue));
        Assert.Equal(
            "Draft 3, Submitted 5, InReview 3, Approved 3, InProgress 4, Completed 8, Rejected 2, Cancelled 2",
            string.Join(", ", dashboard.ByStatus.Select(s => $"{s.Status} {s.Count}")));
        Assert.Equal(
            "Equipment purchase 11, Laptop request 11, Employment letter 8",
            string.Join(", ", dashboard.ByType.Select(t => $"{t.Name} {t.Count}")));
    }

    [Theory]
    [InlineData("admin")]
    [InlineData("requester")]
    [InlineData("manager")]
    [InlineData("agent.it")]
    public async Task Every_figure_matches_the_request_list_for_the_same_user(string userName)
    {
        using var client = await app.SignInAsync(userName);

        var dashboard = await DashboardAsync(client, SampleDates);

        Assert.Equal(await ListCountAsync(client, ""), dashboard.Total);
        Assert.Equal(await ListCountAsync(client, "&overdue=true"), dashboard.Overdue);
        foreach (var status in dashboard.ByStatus)
        {
            Assert.Equal(await ListCountAsync(client, $"&status={status.Status}"), status.Count);
        }

        foreach (var type in dashboard.ByType)
        {
            Assert.Equal(await ListCountAsync(client, $"&typeId={type.TypeId}"), type.Count);
        }

        Assert.Equal(dashboard.Total, dashboard.ByType.Sum(t => t.Count));
        Assert.InRange(dashboard.Total, 1, userName == "admin" ? 30 : 29);
    }

    [Theory]
    [InlineData(1, new[] { 5 }, 5.0)]
    [InlineData(2, new[] { 9, 1, 2 }, 2.0)]
    [InlineData(3, new[] { 10, 1, 4, 3 }, 3.5)]
    public async Task Median_uses_the_middle_of_the_completed_requests(int month, int[] hours, double expected)
    {
        var day = new DateTimeOffset(2020, month, 10, 9, 0, 0, TimeSpan.Zero);
        await using var scope = app.Services.CreateAsyncScope();
        await AddRequestsAsync(scope, (type, people) => hours.Select(h =>
        {
            var request = Submitted(type, people, day);
            request.Approve(people.Manager, null, day);
            request.Assign(people.Admin, people.Agent.Id, day);
            request.Start(people.Agent, day);
            request.Complete(people.Agent, day.AddHours(h));
            return request;
        }));

        var dashboard = await QueryAsync(scope, DateOnly.FromDateTime(day.Date), day);

        Assert.Equal((hours.Length, expected), (dashboard.Total, dashboard.MedianCycleHours));
    }

    [Fact]
    public async Task Date_filter_includes_both_end_dates_and_nothing_outside()
    {
        var midnight = new DateTimeOffset(2020, 6, 10, 0, 0, 0, TimeSpan.Zero);
        await using var scope = app.Services.CreateAsyncScope();
        await AddRequestsAsync(scope, (type, people) =>
            new[] { midnight.AddTicks(-1), midnight, midnight.AddDays(1).AddTicks(-1), midnight.AddDays(1) }
                .Select(created => Draft(type, people, created)));

        Assert.Equal(2, (await QueryAsync(scope, new DateOnly(2020, 6, 10), midnight)).Total);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    public async Task Overdue_starts_just_after_the_due_time(int ticksFromDue, int overdue)
    {
        var day = new DateTimeOffset(2020, 8, 10 + ticksFromDue, 9, 0, 0, TimeSpan.Zero);
        await using var scope = app.Services.CreateAsyncScope();
        await AddRequestsAsync(scope, (type, people) => [Submitted(type, people, day)]);

        var dashboard = await QueryAsync(scope, DateOnly.FromDateTime(day.Date), day.AddHours(24).AddTicks(ticksFromDue));

        Assert.Equal((1, overdue), (dashboard.Open, dashboard.Overdue));
    }

    [Fact]
    public async Task Empty_period_has_zero_counts_and_no_median()
    {
        using var admin = await app.SignInAsync("admin");

        var dashboard = await DashboardAsync(admin, "createdFrom=2019-01-01&createdTo=2019-01-31");

        Assert.Equal((0, 0, 0, null), (dashboard.Total, dashboard.Open, dashboard.Overdue, dashboard.MedianCycleHours));
        Assert.Equal(8, dashboard.ByStatus.Count);
        Assert.Empty(dashboard.ByType);
    }

    [Fact]
    public async Task Reversed_dates_are_refused()
    {
        using var admin = await app.SignInAsync("admin");

        using var response = await admin.GetAsync("/api/dashboard?createdFrom=2027-02-01&createdTo=2027-01-01", Cancellation);

        Assert.Equal(["createdFrom"], await response.ErrorFieldsAsync());
    }

    private sealed record People(Guid RequesterId, Actor Manager, Actor Admin, Actor Agent);

    private static Request Draft(RequestType type, People people, DateTimeOffset now) =>
        Request.CreateDraft(type, people.RequesterId, Priority.Normal, new Dictionary<string, JsonElement>
        {
            ["reason"] = JsonSerializer.SerializeToElement("Test"),
        }, now);

    private static Request Submitted(RequestType type, People people, DateTimeOffset now)
    {
        var request = Draft(type, people, now);
        request.Submit(people.RequesterId, new HashSet<ApproverRole> { ApproverRole.Manager }, now);
        return request;
    }

    /// <summary>Saves requests with chosen dates, which the API does not allow.</summary>
    private static async Task AddRequestsAsync(AsyncServiceScope scope, Func<RequestType, People, IEnumerable<Request>> create)
    {
        var db = scope.ServiceProvider.GetRequiredService<FlowDeskDbContext>();
        var type = RequestType.Create($"Test {Guid.NewGuid():N}", new TemplateDefinition(
            new FormSchema([new("reason", "Reason", FieldType.Text)]), 24, [new(1, ApproverRole.Manager)]), DateTimeOffset.UtcNow);
        db.RequestTypes.Add(type);
        var people = new People(
            (await ActorAsync(scope, "requester")).Id, await ActorAsync(scope, "manager"), await ActorAsync(scope, "admin"), await ActorAsync(scope, "agent.it"));
        db.Requests.AddRange(create(type, people));
        await db.SaveChangesAsync(Cancellation);
    }

    private static async Task<DashboardDto> QueryAsync(AsyncServiceScope scope, DateOnly day, DateTimeOffset now) =>
        await new DashboardQueries(scope.ServiceProvider.GetRequiredService<FlowDeskDbContext>(), new FixedClock(now))
            .GetAsync(day, day, await ActorAsync(scope, "admin"), Cancellation);

    private static async Task<Actor> ActorAsync(AsyncServiceScope scope, string userName)
    {
        var id = await scope.ServiceProvider.GetRequiredService<FlowDeskDbContext>().Users
            .Where(u => u.UserName == $"{userName}@flowdesk.example").Select(u => u.Id).SingleAsync(Cancellation);
        return (await scope.ServiceProvider.GetRequiredService<IUserDirectory>().FindActorAsync(id, Cancellation))!;
    }

    private static async Task<DashboardDto> DashboardAsync(HttpClient client, string query) =>
        (await client.GetFromJsonAsync<DashboardDto>($"/api/dashboard?{query}", Workflow.Json, Cancellation))!;

    private async Task<int> ListCountAsync(HttpClient client, string extra) =>
        (await client.GetFromJsonAsync<PagedResult<RequestSummaryDto>>(
            $"/api/requests?pageSize=1&{SampleDates}{extra}", Workflow.Json, Cancellation))!.TotalCount;
}
