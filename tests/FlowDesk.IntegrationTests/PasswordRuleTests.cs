using FlowDesk.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace FlowDesk.IntegrationTests;

public class PasswordRuleTests(FlowDeskApp app)
{
    [Theory]
    [InlineData("simple1", false)]
    [InlineData("simple12", true)]
    [InlineData("justletters", true)]
    public async Task Password_needs_eight_characters_and_nothing_else(string password, bool accepted)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = new AppUser { DisplayName = "Not saved" };

        foreach (var validator in users.PasswordValidators)
        {
            var result = await validator.ValidateAsync(users, user, password);
            Assert.Equal(accepted, result.Succeeded);
        }
    }
}
