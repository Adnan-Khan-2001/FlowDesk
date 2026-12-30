using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace FlowDesk.Api.Errors;

internal static class ValidationResponse
{
    /// <summary>Names fields the way clients send them, for example "userName" instead of "UserName".</summary>
    public static IActionResult Create(ActionContext context)
    {
        var problem = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>()
            .CreateValidationProblemDetails(context.HttpContext, context.ModelState);
        problem.Errors = problem.Errors
            .GroupBy(e => string.Join('.', e.Key.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName)))
            .ToDictionary(g => g.Key, g => g.SelectMany(e => e.Value).ToArray());
        return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
    }
}
