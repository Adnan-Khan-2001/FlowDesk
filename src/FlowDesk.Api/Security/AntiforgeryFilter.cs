using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace FlowDesk.Api.Security;

/// <summary>
/// Refuses any state-changing request without a valid antiforgery token.
/// Safe methods such as GET are treated as valid by <see cref="IAntiforgery"/>.
/// </summary>
internal sealed class AntiforgeryFilter(IAntiforgery antiforgery, ProblemDetailsFactory problems) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (await antiforgery.IsRequestValidAsync(context.HttpContext))
        {
            return;
        }

        var problem = problems.CreateProblemDetails(
            context.HttpContext,
            StatusCodes.Status400BadRequest,
            title: "The antiforgery token is missing or invalid.");
        problem.Extensions["code"] = "invalid-antiforgery-token";
        context.Result = new ObjectResult(problem) { StatusCode = problem.Status };
    }
}
