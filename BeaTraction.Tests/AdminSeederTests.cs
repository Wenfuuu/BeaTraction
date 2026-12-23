using BeaTraction.Domain.Interfaces;
using BeaTraction.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BeaTraction.Tests;

[Collection(ApiCollection.Name)]
public class AdminSeederTests(ApiFixture api)
{
    [Fact]
    public async Task Configured_admin_can_log_in()
    {
        var (_, user) = await api.LogInAsAdminAsync();

        Assert.Equal("admin", user.Role);
    }

    [Fact]
    public async Task Existing_account_is_not_promoted_or_changed()
    {
        var (_, user) = await api.SignUpAsync();
        using var scope = api.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var passwordBefore = (await users.GetByIdAsync(user.Id))!.Password;

        await scope.ServiceProvider.GetRequiredService<AdminSeeder>()
            .SeedAsync(user.Email, "a-long-admin-password");

        var account = await users.GetByIdAsync(user.Id);
        Assert.Equal("user", account!.Role);
        Assert.Equal(passwordBefore, account.Password);
    }

    [Theory]
    [InlineData("half@example.test", "")]
    [InlineData("", "a-long-admin-password")]
    [InlineData("short@example.test", "short")]
    public async Task Incomplete_or_weak_configuration_stops_startup(string email, string password)
    {
        using var scope = api.Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<AdminSeeder>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => seeder.SeedAsync(email, password));
    }
}
