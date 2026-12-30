using FlowDesk.Application.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FlowDesk.Infrastructure.Identity;

internal sealed class AccountService(UserManager<AppUser> users, SignInManager<AppUser> signIn) : IAccountService
{
    public async Task<CurrentUserDto?> SignInAsync(string userName, string password, CancellationToken cancellationToken)
    {
        var result = await signIn.PasswordSignInAsync(userName, password, isPersistent: false, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            return null;
        }

        var user = await users.FindByNameAsync(userName);
        return user is null ? null : await FindAsync(user.Id, cancellationToken);
    }

    public Task SignOutAsync() => signIn.SignOutAsync();

    public async Task<CurrentUserDto?> FindAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.Users
            .Include(u => u.ApproverRoles)
            .SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var roles = await users.GetRolesAsync(user);
        return new CurrentUserDto(
            user.Id,
            user.UserName!,
            user.DisplayName,
            [.. roles.Order()],
            [.. user.ApproverRoles.Select(r => r.ApproverRole.ToString()).Order()]);
    }
}
