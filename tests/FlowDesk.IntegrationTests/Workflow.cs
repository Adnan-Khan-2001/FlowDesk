using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FlowDesk.Application.Requests;
using FlowDesk.Application.Templates;

namespace FlowDesk.IntegrationTests;

/// <summary>Drives the API the way the web app will, so tests read as a story.</summary>
internal static class Workflow
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public static async Task<HttpClient> SignInAsync(this FlowDeskApp app, string name)
    {
        var client = app.CreateSession();
        using var response = await client.LoginAsync($"{name}@flowdesk.example", app.DemoPassword);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    public static object Template(params string[] approverRoles) => new
    {
        dueHours = 24,
        formSchema = new { fields = new object[] { new { key = "reason", label = "Reason", type = "text", required = true, maxLength = 50 } } },
        steps = approverRoles.Select((role, i) => new { sequence = i + 1, approverRole = role }),
    };

    /// <summary>Creates a request type that only this test uses.</summary>
    public static async Task<RequestTypeDto> CreateTypeAsync(this FlowDeskApp app, params string[] approverRoles)
    {
        using var admin = await app.SignInAsync("admin");
        var body = JsonSerializer.SerializeToNode(Template(approverRoles))!.AsObject();
        body["name"] = $"Test {Guid.NewGuid():N}";
        using var response = await admin.PostWithTokenAsync("/api/request-types", body);
        return await response.ReadAsync<RequestTypeDto>(HttpStatusCode.Created);
    }

    public static async Task<RequestDetailDto> CreateDraftAsync(this HttpClient client, Guid typeId, object? payload = null)
    {
        using var response = await client.PostWithTokenAsync(
            "/api/requests", new { typeId, priority = "Normal", payload = payload ?? new { reason = "Needed for work" } });
        return await response.ReadAsync<RequestDetailDto>(HttpStatusCode.Created);
    }

    public static async Task<RequestDetailDto> SubmitNewAsync(this HttpClient client, Guid typeId)
    {
        var draft = await client.CreateDraftAsync(typeId);
        return await client.DoAsync(draft, "submit");
    }

    public static Task<HttpResponseMessage> TryAsync(this HttpClient client, RequestDetailDto request, string action, object? extra = null)
    {
        var body = JsonSerializer.SerializeToNode(extra ?? new { })!.AsObject();
        body["rowVersion"] = Convert.ToBase64String(request.RowVersion);
        return client.PostWithTokenAsync($"/api/requests/{request.Id}/{action}", body);
    }

    public static async Task<RequestDetailDto> DoAsync(this HttpClient client, RequestDetailDto request, string action, object? extra = null)
    {
        using var response = await client.TryAsync(request, action, extra);
        return await response.ReadAsync<RequestDetailDto>(HttpStatusCode.OK);
    }

    public static async Task<RequestDetailDto> GetRequestAsync(this HttpClient client, Guid id) =>
        (await client.GetFromJsonAsync<RequestDetailDto>($"/api/requests/{id}", Json, Cancellation))!;

    public static async Task<HttpStatusCode> StatusOfAsync(this HttpClient client, Guid id)
    {
        using var response = await client.GetAsync($"/api/requests/{id}", Cancellation);
        return response.StatusCode;
    }

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync(Cancellation);
        Assert.True(expected == response.StatusCode, $"Expected {expected} but got {response.StatusCode}: {text}");
        return JsonSerializer.Deserialize<T>(text, Json)!;
    }

    public static async Task<string> ConflictCodeAsync(this HttpResponseMessage response) =>
        (await response.ReadAsync<JsonElement>(HttpStatusCode.Conflict)).GetProperty("code").GetString()!;

    public static async Task<string[]> ErrorFieldsAsync(this HttpResponseMessage response) =>
        [.. (await response.ReadAsync<JsonElement>(HttpStatusCode.BadRequest)).GetProperty("errors").EnumerateObject().Select(e => e.Name).Order()];
}
