namespace FlowDesk.Application.Accounts;

public static class AppRoles
{
    public const string Requester = "Requester";
    public const string Approver = "Approver";
    public const string Agent = "Agent";
    public const string Admin = "Admin";

    public static readonly IReadOnlyList<string> All = [Requester, Approver, Agent, Admin];
}
