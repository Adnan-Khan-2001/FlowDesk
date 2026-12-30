using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FlowDesk.Application.Common;
using FlowDesk.Application.Templates;

namespace FlowDesk.IntegrationTests;

public class RequestTypeTests(FlowDeskApp app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Publishing_creates_the_next_version()
    {
        var type = await app.CreateTypeAsync("Manager");
        using var admin = await app.SignInAsync("admin");

        using var response = await admin.PostWithTokenAsync($"/api/request-types/{type.Id}/versions", Workflow.Template("Manager", "Finance"));

        var published = await response.ReadAsync<RequestTypeDto>(HttpStatusCode.Created);
        Assert.Equal((1, 2), (type.Version, published.Version));
        Assert.Equal(["Manager", "Finance"], published.Steps.Select(s => s.ApproverRole.ToString()));
    }

    [Fact]
    public async Task Inactive_type_is_hidden_from_requesters_and_refuses_requests()
    {
        var type = await app.CreateTypeAsync("Manager");
        using var admin = await app.SignInAsync("admin");
        using var requester = await app.SignInAsync("requester");
        var draft = await requester.CreateDraftAsync(type.Id);

        using var deactivate = await admin.SendWithTokenAsync(HttpMethod.Patch, $"/api/request-types/{type.Id}", new { active = false });
        Assert.False((await deactivate.ReadAsync<RequestTypeDto>(HttpStatusCode.OK)).Active);

        Assert.DoesNotContain(await ListAsync(requester), t => t.Id == type.Id);
        Assert.Contains(await ListAsync(admin), t => t.Id == type.Id);
        using var submit = await requester.TryAsync(draft, "submit");
        Assert.Equal("type-inactive", await submit.ConflictCodeAsync());
    }

    [Fact]
    public async Task Duplicate_name_is_refused()
    {
        var type = await app.CreateTypeAsync("Manager");
        using var admin = await app.SignInAsync("admin");
        var body = JsonSerializer.SerializeToNode(Workflow.Template("Manager"))!.AsObject();
        body["name"] = type.Name;

        using var response = await admin.PostWithTokenAsync("/api/request-types", body);

        Assert.Equal(["name"], await response.ErrorFieldsAsync());
    }

    [Fact]
    public async Task Invalid_template_lists_its_mistakes()
    {
        using var admin = await app.SignInAsync("admin");

        using var response = await admin.PostWithTokenAsync("/api/request-types", new
        {
            name = "Invalid",
            dueHours = 0,
            formSchema = new { fields = Array.Empty<object>() },
            steps = new[] { new { sequence = 1, approverRole = "Manager" }, new { sequence = 1, approverRole = "Finance" } },
        });

        Assert.Equal(["dueHours", "formSchema.fields", "steps"], await response.ErrorFieldsAsync());
    }

    [Fact]
    public async Task Unknown_values_are_refused_without_exposing_internals()
    {
        using var admin = await app.SignInAsync("admin");

        using var response = await admin.PostWithTokenAsync("/api/request-types", new
        {
            name = "Unknown role",
            dueHours = 1,
            formSchema = new { fields = new[] { new { key = "a", label = "A", type = "text" } } },
            steps = new[] { new { sequence = 1, approverRole = "Chef" } },
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("FlowDesk.", await response.Content.ReadAsStringAsync(Cancellation));
    }

    private static async Task<IReadOnlyList<RequestTypeDto>> ListAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<PagedResult<RequestTypeDto>>("/api/request-types?pageSize=100", Workflow.Json, Cancellation))!.Items;
}
