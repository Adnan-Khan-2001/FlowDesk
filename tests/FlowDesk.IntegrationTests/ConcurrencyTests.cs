using System.Data.Common;
using System.Net;
using FlowDesk.Application.Accounts;
using FlowDesk.Application.Common;
using FlowDesk.Domain.Common;
using FlowDesk.Domain.Requests;
using FlowDesk.Infrastructure.Persistence;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace FlowDesk.IntegrationTests;

public class ConcurrencyTests(FlowDeskApp app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Two_managers_approving_at_once_produce_one_decision()
    {
        var type = await app.CreateTypeAsync("Manager", "Finance");
        using var requester = await app.SignInAsync("requester");
        using var first = await app.SignInAsync("manager");
        using var second = await app.SignInAsync("manager2");

        // Repeated, because a single attempt might not overlap.
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var request = await requester.SubmitNewAsync(type.Id);

            var responses = await Task.WhenAll(first.TryAsync(request, "approve"), second.TryAsync(request, "approve"));

            Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], responses.Select(r => r.StatusCode).Order());
            Assert.Equal("stale-request", await responses.Single(r => r.StatusCode == HttpStatusCode.Conflict).ConflictCodeAsync());
            var after = await requester.GetRequestAsync(request.Id);
            Assert.Single(after.Timeline, a => a.Action == ActivityAction.StepApproved);
            Assert.Equal(2, after.Steps.Single(s => s.IsCurrent).Sequence);
        }
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("reject")]
    public async Task Approver_with_an_outdated_page_is_told_that_a_colleague_decided(string firstDecision)
    {
        var type = await app.CreateTypeAsync("Manager");
        using var requester = await app.SignInAsync("requester");
        using var first = await app.SignInAsync("manager");
        using var second = await app.SignInAsync("manager2");
        using var otherRole = await app.SignInAsync("hrlead");
        var opened = await requester.SubmitNewAsync(type.Id);

        await first.DoAsync(opened, firstDecision, new { comment = "Decided first" });

        using var late = await second.TryAsync(opened, "approve");
        Assert.Equal("stale-request", await late.ConflictCodeAsync());
        using var unrelated = await otherRole.TryAsync(opened, "approve");
        Assert.Equal(HttpStatusCode.NotFound, unrelated.StatusCode);
    }

    [Fact]
    public async Task Database_refuses_a_second_decision_that_was_loaded_before_the_first_was_saved()
    {
        var type = await app.CreateTypeAsync("Manager");
        using var requester = await app.SignInAsync("requester");
        var id = (await requester.SubmitNewAsync(type.Id)).Id;
        await using var scopeA = app.Services.CreateAsyncScope();
        await using var scopeB = app.Services.CreateAsyncScope();
        var (storeA, requestA, actorA) = await LoadAsync(scopeA, id, "manager");
        var (storeB, requestB, actorB) = await LoadAsync(scopeB, id, "manager2");

        requestA.Approve(actorA, null, DateTimeOffset.UtcNow);
        requestB.Reject(actorB, "Too late", DateTimeOffset.UtcNow);
        await storeA.SaveAsync(Cancellation);

        await Assert.ThrowsAsync<ConflictException>(() => storeB.SaveAsync(Cancellation));
        Assert.Equal(RequestStatus.Approved, (await requester.GetRequestAsync(id)).Status);
    }

    [Fact]
    public async Task Request_that_changes_while_it_is_being_read_counts_as_stale()
    {
        var type = await app.CreateTypeAsync("Manager", "Finance");
        using var requester = await app.SignInAsync("requester");
        using var first = await app.SignInAsync("manager");
        var request = await requester.SubmitNewAsync(type.Id);
        var pause = new BeforeSecondQuery();
        await using var slowApp = app.WithWebHostBuilder(host => host.ConfigureTestServices(
            services => services.ConfigureDbContext<FlowDeskDbContext>(options => options.AddInterceptors(pause))));
        await using var scope = slowApp.Services.CreateAsyncScope();

        // The request and its approvals are read by separate queries. The colleague decides between them.
        await Assert.ThrowsAsync<ConflictException>(
            () => LoadAsync(scope, request.Id, "manager2", () => pause.Action = () => first.DoAsync(request, "approve")));

        Assert.Null(pause.Action);
    }

    [Fact]
    public async Task Failure_while_saving_leaves_nothing_behind()
    {
        var type = await app.CreateTypeAsync("Manager");
        using var requester = await app.SignInAsync("requester");
        var before = await requester.SubmitNewAsync(type.Id);

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var (store, request, actor) = await LoadAsync(scope, before.Id, "manager");
            request.Approve(actor, null, DateTimeOffset.UtcNow);
            // No such user, so the database refuses this row after accepting others.
            store.Add(new Notification(Guid.NewGuid(), request.Id, "Unreachable", DateTimeOffset.UtcNow));
            await Assert.ThrowsAsync<DbUpdateException>(() => store.SaveAsync(Cancellation));
        }

        var after = await requester.GetRequestAsync(before.Id);
        Assert.Equal(RequestStatus.Submitted, after.Status);
        Assert.Null(Assert.Single(after.Steps).Decision);
        Assert.Equal(before.Timeline.Count, after.Timeline.Count);
        Assert.Equal(before.RowVersion, after.RowVersion);
    }

    [Fact]
    public async Task Stale_version_is_refused()
    {
        var type = await app.CreateTypeAsync("Manager");
        using var requester = await app.SignInAsync("requester");
        var draft = await requester.CreateDraftAsync(type.Id);
        await requester.DoAsync(draft, "submit");

        using var response = await requester.TryAsync(draft, "cancel");

        Assert.Equal("stale-request", await response.ConflictCodeAsync());
    }

    private static async Task<(IWorkflowStore Store, Request Request, Actor Actor)> LoadAsync(
        AsyncServiceScope scope, Guid requestId, string userName, Action? beforeReading = null)
    {
        var services = scope.ServiceProvider;
        var userId = await services.GetRequiredService<FlowDeskDbContext>().Users
            .Where(u => u.UserName == $"{userName}@flowdesk.example").Select(u => u.Id).SingleAsync(Cancellation);
        var actor = (await services.GetRequiredService<IUserDirectory>().FindActorAsync(userId, Cancellation))!;
        var store = services.GetRequiredService<IWorkflowStore>();
        beforeReading?.Invoke();
        return (store, (await store.FindRequestAsync(requestId, actor, Cancellation))!, actor);
    }

    /// <summary>Runs an action once, between the first and the second query that follow after it was set.</summary>
    private sealed class BeforeSecondQuery : DbCommandInterceptor
    {
        private int _queries;

        public Func<Task>? Action { get; set; }

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (Action is { } action && ++_queries == 2)
            {
                Action = null;
                await action();
            }

            return result;
        }
    }
}
