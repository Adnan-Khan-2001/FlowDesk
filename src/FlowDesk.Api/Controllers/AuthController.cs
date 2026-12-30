using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using FlowDesk.Application.Accounts;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowDesk.Api.Controllers;

public sealed record LoginRequest(
    [Required, StringLength(256)] string UserName,
    [Required, StringLength(128)] string Password);

public sealed record AntiforgeryTokenResponse(string Token);

[ApiController]
[Route("api/auth")]
public sealed partial class AuthController(IAccountService accounts, ILogger<AuthController> logger) : ControllerBase
{
    /// <summary>Issues a token tied to the current user, so clients must request a new one after signing in or out.</summary>
    [HttpGet("antiforgery")]
    [AllowAnonymous]
    [ProducesResponseType<AntiforgeryTokenResponse>(StatusCodes.Status200OK)]
    public AntiforgeryTokenResponse GetAntiforgeryToken([FromServices] IAntiforgery antiforgery) =>
        new(antiforgery.GetAndStoreTokens(HttpContext).RequestToken!);

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<CurrentUserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CurrentUserDto>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await accounts.SignInAsync(request.UserName, request.Password, cancellationToken);
        if (user is null)
        {
            LogSignInRefused(logger);
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "The email or password is incorrect.");
        }

        LogSignedIn(logger, user.Id);
        return user;
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await accounts.SignOutAsync();
        return NoContent();
    }

    [HttpGet("me")]
    [ProducesResponseType<CurrentUserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CurrentUserDto>> Me(CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await accounts.FindAsync(userId, cancellationToken);
        return user is null ? Unauthorized() : user;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} signed in")]
    private static partial void LogSignedIn(ILogger logger, Guid userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sign-in refused")]
    private static partial void LogSignInRefused(ILogger logger);
}
