namespace FlowDesk.Application.Accounts;

public sealed record CurrentUserDto(
    Guid Id,
    string UserName,
    string DisplayName,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> ApproverRoles);
