using System.Net.Http.Json;
using FlowDesk.Infrastructure.Persistence;
using FlowDesk.Infrastructure.Seeding;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

[assembly: AssemblyFixture(typeof(FlowDesk.IntegrationTests.FlowDeskApp))]

namespace FlowDesk.IntegrationTests;

/// <summary>
/// Runs the real application against its own SQL Server database, created for this test run and dropped afterwards.
/// Set FLOWDESK_TEST_SQL to use a server other than LocalDB.
/// </summary>
public sealed class FlowDeskApp : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string LocalDb = @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True";

    private readonly string _connectionString = new SqlConnectionStringBuilder(
        Environment.GetEnvironmentVariable("FLOWDESK_TEST_SQL") is { Length: > 0 } server ? server : LocalDb)
    {
        InitialCatalog = $"FlowDesk_Test_{Guid.NewGuid():N}",
    }.ConnectionString;

    public string DemoPassword { get; } = $"Aa1!{Guid.NewGuid():N}";

    /// <summary>The UTC date the sample requests are counted back from.</summary>
    public DateOnly SeededOn { get; private set; }

    public async ValueTask InitializeAsync()
    {
        SeededOn = DateOnly.FromDateTime(DateTime.UtcNow);
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<FlowDeskDbContext>().Database.MigrateAsync();
        await SeedAsync();
    }

    public async Task SeedAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DemoSeeder>().SeedAsync(DemoPassword, CancellationToken.None);
    }

    public override async ValueTask DisposeAsync()
    {
        await using (var scope = Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<FlowDeskDbContext>().Database.EnsureDeletedAsync();
        }

        await base.DisposeAsync();
    }

    /// <summary>A separate browser-like session: HTTPS, its own cookies, no redirects followed.</summary>
    public HttpClient CreateSession() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
    });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Production settings, so the tests cover the secure cookie configuration.
        builder.UseEnvironment("Production");
        builder.UseSetting("ConnectionStrings:FlowDesk", _connectionString);
    }
}

internal static class SessionExtensions
{
    private sealed record TokenResponse(string Token);

    public static Task<HttpResponseMessage> PostWithTokenAsync(this HttpClient client, string path, object? body = null) =>
        client.SendWithTokenAsync(HttpMethod.Post, path, body);

    public static Task<HttpResponseMessage> PutWithTokenAsync(this HttpClient client, string path, object body) =>
        client.SendWithTokenAsync(HttpMethod.Put, path, body);

    public static async Task<HttpResponseMessage> SendWithTokenAsync(this HttpClient client, HttpMethod method, string path, object? body)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var token = await client.GetFromJsonAsync<TokenResponse>("/api/auth/antiforgery", cancellationToken);
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Add("X-XSRF-TOKEN", token!.Token);
        request.Content = body is null ? null : JsonContent.Create(body);
        return await client.SendAsync(request, cancellationToken);
    }

    public static Task<HttpResponseMessage> LoginAsync(this HttpClient client, string userName, string password) =>
        client.PostWithTokenAsync("/api/auth/login", new { userName, password });
}
