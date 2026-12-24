using System.Net;
using System.Net.Http.Json;
using BeaTraction.Application.DTOs.Users.Response;

namespace BeaTraction.Tests;

[Collection(ApiCollection.Name)]
public class UserTests(ApiFixture api)
{
    [Fact]
    public async Task Profile_requires_login()
    {
        var response = await api.CreateClient().GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Signed_up_user_can_read_own_profile()
    {
        var (client, user) = await api.SignUpAsync();

        var profile = await client.GetFromJsonAsync<UserDto>("/api/users/me");

        Assert.Equal(user.Id, profile!.Id);
    }

    [Fact]
    public async Task Sign_up_ignores_a_requested_admin_role()
    {
        var response = await api.CreateClient().PostAsJsonAsync("/api/users/register", new
        {
            name = "Visitor",
            email = "wants-admin@example.test",
            password = "test-password",
            role = "admin"
        });

        var user = await response.Content.ReadFromJsonAsync<UserDto>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("user", user!.Role);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("false", false)]
    public async Task Auth_cookie_is_secure_unless_disabled(string? setting, bool expectedSecure)
    {
        Environment.SetEnvironmentVariable("AUTH_COOKIE_SECURE", setting);
        try
        {
            var (_, user) = await api.SignUpAsync();

            var response = await api.CreateClient().PostAsJsonAsync("/api/users/login", new
            {
                email = user.Email,
                password = ApiFixture.Password
            });

            var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
            Assert.StartsWith("authToken=", cookie);
            Assert.Contains("httponly", cookie);
            Assert.Equal(expectedSecure, cookie.Contains("; secure"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("AUTH_COOKIE_SECURE", null);
        }
    }
}
