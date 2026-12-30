using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;

namespace FlowDesk.Api.Security;

internal static class SecuritySetup
{
    public const string AntiforgeryHeader = "X-XSRF-TOKEN";

    public static void AddApiSecurity(this WebApplicationBuilder builder)
    {
        // Only local development and the local container demo run without HTTPS.
        var securePolicy = builder.Configuration.RequiresHttps()
            ? CookieSecurePolicy.Always
            : CookieSecurePolicy.SameAsRequest;

        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "FlowDesk.Session";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = securePolicy;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = true;

            // An API answers with a status code; the web app decides what to show.
            options.Events.OnRedirectToLogin = context => Respond(context.HttpContext, StatusCodes.Status401Unauthorized);
            options.Events.OnRedirectToAccessDenied = context => Respond(context.HttpContext, StatusCodes.Status403Forbidden);
        });

        builder.Services.AddAntiforgery(options =>
        {
            options.HeaderName = AntiforgeryHeader;
            options.Cookie.Name = "FlowDesk.Antiforgery";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = securePolicy;
        });

        // Endpoints are private unless they opt out with [AllowAnonymous].
        builder.Services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        // Containers lose their file system on restart, which would sign everyone out.
        if (builder.Configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
        {
            builder.Services.AddDataProtection()
                .SetApplicationName("FlowDesk")
                .PersistKeysToFileSystem(new DirectoryInfo(keysPath));
        }
    }

    public static bool RequiresHttps(this IConfiguration configuration) =>
        configuration.GetValue("Security:RequireHttps", defaultValue: true);

    private static Task Respond(HttpContext context, int statusCode)
    {
        context.Response.StatusCode = statusCode;
        return Task.CompletedTask;
    }
}
