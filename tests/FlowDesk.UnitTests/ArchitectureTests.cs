using System.Reflection;
using FlowDesk.Application.Accounts;
using FlowDesk.Domain.Approvals;

namespace FlowDesk.UnitTests;

public class ArchitectureTests
{
    [Fact]
    public void Domain_depends_only_on_the_base_class_library()
    {
        Assert.All(ReferencesOf(typeof(ApproverRole).Assembly), name => Assert.StartsWith("System.", name));
    }

    [Fact]
    public void Application_depends_only_on_the_domain()
    {
        Assert.All(
            ReferencesOf(typeof(IAccountService).Assembly),
            name => Assert.True(name.StartsWith("System.", StringComparison.Ordinal) || name == "FlowDesk.Domain", name));
    }

    private static IEnumerable<string> ReferencesOf(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(reference => reference.Name!);
}
