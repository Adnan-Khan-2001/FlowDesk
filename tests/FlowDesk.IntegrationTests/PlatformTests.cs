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
    public async Task Seeding_again_adds_nothing()
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlowDeskDbContext>();
        var before = (await db.Users.CountAsync(Cancellation), await db.UserRoles.CountAsync(Cancellation));

        var samples = await SampleCountAsync(db);
        await app.SeedAsync();

        Assert.Equal(before, (await db.Users.CountAsync(Cancellation), await db.UserRoles.CountAsync(Cancellation)));
        Assert.Equal((30, 30), (samples, await SampleCountAsync(db)));
    }

    private Task<int> SampleCountAsync(FlowDeskDbContext db)
    {
        var today = new DateTimeOffset(app.SeededOn.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        return db.Requests.CountAsync(r => r.CreatedAt < today && r.CreatedAt > today.AddDays(-60), Cancellation);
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
