namespace FlowDesk.Application.Accounts;

public interface IAccountService
{
    /// <summary>Starts a session. Returns null when the credentials are refused, without saying why.</summary>
    Task<CurrentUserDto?> SignInAsync(string userName, string password, CancellationToken cancellationToken);

    Task SignOutAsync();

    Task<CurrentUserDto?> FindAsync(Guid userId, CancellationToken cancellationToken);
}
