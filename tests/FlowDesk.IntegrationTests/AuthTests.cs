using System.Net;
using System.Net.Http.Json;
using FlowDesk.Application.Accounts;
using Microsoft.AspNetCore.Mvc;

namespace FlowDesk.IntegrationTests;

public class AuthTests(FlowDeskApp app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("requester@flowdesk.example", "Requester", "")]
    [InlineData("manager@flowdesk.example", "Approver,Requester", "Manager")]
    [InlineData("itlead@flowdesk.example", "Approver", "ITLead")]
    [InlineData("agent.it@flowdesk.example", "Agent", "")]
    [InlineData("admin@flowdesk.example", "Admin", "")]
    public async Task Each_role_can_sign_in_and_read_its_own_account(string userName, string roles, string approverRoles)
    {
        using var client = app.CreateSession();

        using var login = await client.LoginAsync(userName, app.DemoPassword);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var me = await client.GetFromJsonAsync<CurrentUserDto>("/api/auth/me", Cancellation);
        Assert.Equal(userName, me!.UserName);
        Assert.Equal(roles, string.Join(',', me.Roles));
        Assert.Equal(approverRoles, string.Join(',', me.ApproverRoles));
    }

    [Fact]
    public async Task Wrong_password_and_unknown_user_get_the_same_answer()
    {
        using var client = app.CreateSession();

        using var wrongPassword = await client.LoginAsync("requester2@flowdesk.example", "not-the-password");
        using var unknownUser = await client.LoginAsync("nobody@flowdesk.example", "not-the-password");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownUser.StatusCode);
        var first = await wrongPassword.Content.ReadFromJsonAsync<ProblemDetails>(Cancellation);
        var second = await unknownUser.Content.ReadFromJsonAsync<ProblemDetails>(Cancellation);
        Assert.Equal(first!.Title, second!.Title);
    }

    [Fact]
    public async Task Account_locks_after_five_wrong_passwords()
    {
        using var client = app.CreateSession();
        // No other test signs in as this user.
        const string userName = "procurement@flowdesk.example";

        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var refused = await client.LoginAsync(userName, "not-the-password");
        }

        using var correct = await client.LoginAsync(userName, app.DemoPassword);
        Assert.Equal(HttpStatusCode.Unauthorized, correct.StatusCode);
    }

    [Fact]
    public async Task Missing_credentials_return_an_error_for_each_field()
    {
        using var client = app.CreateSession();

        using var response = await client.LoginAsync("", "");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Cancellation);
        Assert.Equal(["password", "userName"], problem!.Errors.Keys.Order());
    }

    [Fact]
    public async Task Request_without_a_session_is_refused_as_problem_details()
    {
        using var client = app.CreateSession();

        using var response = await client.GetAsync("/api/auth/me", Cancellation);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Change_without_an_antiforgery_token_is_refused()
    {
        using var client = app.CreateSession();
        using var login = await client.LoginAsync("requester@flowdesk.example", app.DemoPassword);

        using var response = await client.PostAsync("/api/auth/logout", content: null, Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var me = await client.GetAsync("/api/auth/me", Cancellation);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        using var client = app.CreateSession();
        using var login = await client.LoginAsync("requester@flowdesk.example", app.DemoPassword);

        using var logout = await client.PostWithTokenAsync("/api/auth/logout");

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        using var me = await client.GetAsync("/api/auth/me", Cancellation);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task Session_cookie_is_secure_http_only_and_same_site()
    {
        using var client = app.CreateSession();

        using var login = await client.LoginAsync("requester@flowdesk.example", app.DemoPassword);

        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"), c => c.StartsWith("FlowDesk.Session="));
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
    }
}
