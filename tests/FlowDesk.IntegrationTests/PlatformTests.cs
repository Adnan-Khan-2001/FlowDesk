using System.Net;
using FlowDesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FlowDesk.IntegrationTests;

public class PlatformTests(FlowDeskApp app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Health_endpoint_reports_a_reachable_database()
    {
        using var client = app.CreateSession();

        Assert.Equal("Healthy", await client.GetStringAsync("/health", Cancellation));
    }

    [Fact]
    public async Task Unknown_api_path_returns_404()
    {
        using var client = app.CreateSession();

        using var response = await client.GetAsync("/api/does-not-exist", Cancellation);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Seeding_again_does_not_duplicate_accounts()
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlowDeskDbContext>();
        var before = (await db.Users.CountAsync(Cancellation), await db.UserRoles.CountAsync(Cancellation));

        await app.SeedAsync();

        Assert.Equal(before, (await db.Users.CountAsync(Cancellation), await db.UserRoles.CountAsync(Cancellation)));
    }

    [Fact]
    public async Task Migrations_match_the_model()
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlowDeskDbContext>();

        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync(Cancellation));
    }
}
