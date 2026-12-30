using FlowDesk.Infrastructure.Persistence;
using FlowDesk.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;

namespace FlowDesk.Api;

/// <summary>
/// Commands that change the database and exit: "migrate", "seed" and "reset".
/// The web application never does any of them on startup, so releases stay controlled.
/// </summary>
internal static class MaintenanceCommands
{
    public static bool IsCommand(string[] args) => args is ["migrate"] or ["seed"] or ["reset"];

    public static async Task<int> RunAsync(IServiceProvider services, string command)
    {
        await using var scope = services.CreateAsyncScope();

        if (command == "migrate")
        {
            await scope.ServiceProvider.GetRequiredService<FlowDeskDbContext>().Database.MigrateAsync();
            Console.WriteLine("Database is up to date.");
            return 0;
        }

        var configuration = services.GetRequiredService<IConfiguration>();
        if (command == "reset" && !configuration.GetValue("Seed:AllowReset", defaultValue: false))
        {
            Console.Error.WriteLine("Reset deletes every request. Set Seed:AllowReset to true if this database holds only demo data.");
            return 1;
        }

        var password = configuration["Seed:DemoPassword"];
        if (string.IsNullOrWhiteSpace(password))
        {
            Console.Error.WriteLine("Set Seed:DemoPassword before seeding. See README.md.");
            return 1;
        }

        var seeder = scope.ServiceProvider.GetRequiredService<DemoSeeder>();
        if (command == "reset")
        {
            await seeder.ResetAsync(password, CancellationToken.None);
        }
        else
        {
            await seeder.SeedAsync(password, CancellationToken.None);
        }

        Console.WriteLine("Demo accounts, request types and sample requests are ready.");
        return 0;
    }
}
