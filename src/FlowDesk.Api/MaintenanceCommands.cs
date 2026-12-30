using FlowDesk.Infrastructure.Persistence;
using FlowDesk.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;

namespace FlowDesk.Api;

/// <summary>
/// Commands that change the database and exit: "migrate" and "seed".
/// The web application never does either on startup, so releases stay controlled.
/// </summary>
internal static class MaintenanceCommands
{
    public static bool IsCommand(string[] args) => args is ["migrate"] or ["seed"];

    public static async Task<int> RunAsync(WebApplication app, string command)
    {
        await using var scope = app.Services.CreateAsyncScope();

        if (command == "migrate")
        {
            await scope.ServiceProvider.GetRequiredService<FlowDeskDbContext>().Database.MigrateAsync();
            Console.WriteLine("Database is up to date.");
            return 0;
        }

        var password = app.Configuration["Seed:DemoPassword"];
        if (string.IsNullOrWhiteSpace(password))
        {
            Console.Error.WriteLine("Set Seed:DemoPassword before seeding. See README.md.");
            return 1;
        }

        await scope.ServiceProvider.GetRequiredService<DemoSeeder>().SeedAsync(password, CancellationToken.None);
        Console.WriteLine("Demo accounts, request types and sample requests are ready.");
        return 0;
    }
}
