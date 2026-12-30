using FlowDesk.Api;
using FlowDesk.Domain.Approvals;
using FlowDesk.Domain.Requests;
using FlowDesk.Domain.Templates;
using FlowDesk.Infrastructure.Persistence;
using FlowDesk.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FlowDesk.IntegrationTests;

public class ResetTests(FlowDeskApp app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reset_restores_the_original_demo_data()
    {
        // Resetting would break the tests running beside this one, so it gets its own database.
        await using var own = new FlowDeskApp();
        await own.InitializeAsync();
        await using var scope = own.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlowDeskDbContext>();
        db.RequestTypes.Add(RequestType.Create("Left by a visitor", new TemplateDefinition(
            new FormSchema([new("note", "Note", FieldType.Text)]), 24, [new(1, ApproverRole.Manager)]), DateTimeOffset.UtcNow));
        await db.SaveChangesAsync(Cancellation);
        await db.Users.ExecuteUpdateAsync(user => user.SetProperty(u => u.LockoutEnd, DateTimeOffset.UtcNow.AddHours(1)), Cancellation);
        var oldRequests = await db.Requests.Select(r => r.Id).ToListAsync(Cancellation);

        await scope.ServiceProvider.GetRequiredService<DemoSeeder>().ResetAsync(own.DemoPassword, Cancellation);

        Assert.Equal(
            ["Employment letter", "Equipment purchase", "Laptop request"],
            await db.RequestTypes.OrderBy(t => t.Name).Select(t => t.Name).ToListAsync(Cancellation));
        Assert.Equal(30, await db.Requests.CountAsync(Cancellation));
        Assert.False(await db.Requests.AnyAsync(r => oldRequests.Contains(r.Id), Cancellation));
        Assert.Equal((11, 0), (await db.Users.CountAsync(Cancellation), await db.Users.CountAsync(u => u.LockoutEnd != null, Cancellation)));
        using var requester = await own.SignInAsync("requester");
    }

    [Fact]
    public async Task Reset_is_refused_unless_the_setting_allows_it()
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlowDeskDbContext>();
        var id = await db.Set<Request>().OrderBy(r => r.Number).Select(r => r.Id).FirstAsync(Cancellation);

        Assert.Equal(1, await MaintenanceCommands.RunAsync(app.Services, "reset"));

        Assert.True(await db.Requests.AnyAsync(r => r.Id == id, Cancellation));
    }
}
