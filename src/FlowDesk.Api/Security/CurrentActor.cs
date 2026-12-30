using System.Security.Claims;
using FlowDesk.Application.Accounts;
using FlowDesk.Domain.Common;

namespace FlowDesk.Api.Security;

/// <summary>The signed-in user, with roles read from the database once per HTTP request.</summary>
public sealed class CurrentActor(IHttpContextAccessor http, IUserDirectory users)
{
    private Actor? _actor;

    public Guid Id => Guid.Parse(http.HttpContext!.User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<Actor> GetAsync(CancellationToken cancellationToken) =>
        _actor ??= await users.FindActorAsync(Id, cancellationToken)
            ?? throw new ForbiddenException("Your account is no longer available.");
}
