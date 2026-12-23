using System.Net;

namespace BeaTraction.Tests;

[Collection(ApiCollection.Name)]
public class AccessControlTests(ApiFixture api)
{
    private const string AnyId = "11111111-1111-1111-1111-111111111111";

    [Theory]
    [InlineData("GET", "/api/users")]
    [InlineData("GET", "/api/registrations")]
    [InlineData("GET", "/api/dashboard/attraction-stats")]
    [InlineData("GET", "/api/dashboard/schedules-with-attractions")]
    [InlineData("POST", "/api/attractions")]
    [InlineData("PUT", $"/api/attractions/{AnyId}")]
    [InlineData("DELETE", $"/api/attractions/{AnyId}")]
    [InlineData("POST", "/api/schedules")]
    [InlineData("PUT", $"/api/schedules/{AnyId}")]
    [InlineData("DELETE", $"/api/schedules/{AnyId}")]
    [InlineData("POST", "/api/scheduleattractions")]
    [InlineData("DELETE", $"/api/scheduleattractions/{AnyId}")]
    public async Task Admin_endpoint_rejects_visitors_and_normal_users(string method, string path)
    {
        var (user, _) = await api.SignUpAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(api.CreateClient(), method, path));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(user, method, path));
    }

    [Theory]
    [InlineData("/api/users")]
    [InlineData("/api/registrations")]
    [InlineData("/api/dashboard/attraction-stats")]
    [InlineData("/api/dashboard/schedules-with-attractions")]
    public async Task Admin_can_read_admin_endpoints(string path)
    {
        var (admin, _) = await api.LogInAsAdminAsync();

        Assert.Equal(HttpStatusCode.OK, await SendAsync(admin, "GET", path));
    }

    [Theory]
    [InlineData("/api/registrations/user/")]
    [InlineData("/api/dashboard/user-attractions/")]
    public async Task Per_user_data_is_limited_to_the_owner_and_admins(string path)
    {
        var (owner, ownerProfile) = await api.SignUpAsync();
        var (stranger, _) = await api.SignUpAsync();
        var (admin, _) = await api.LogInAsAdminAsync();
        var ownerPath = path + ownerProfile.Id;

        Assert.Equal(HttpStatusCode.OK, await SendAsync(owner, "GET", ownerPath));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(admin, "GET", ownerPath));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(stranger, "GET", ownerPath));
    }

    private static async Task<HttpStatusCode> SendAsync(HttpClient client, string method, string path)
    {
        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));
        return response.StatusCode;
    }
}
