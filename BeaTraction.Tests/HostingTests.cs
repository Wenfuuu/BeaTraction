using System.Net;
using System.Text.Json;

namespace BeaTraction.Tests;

[Collection(ApiCollection.Name)]
public class HostingTests(ApiFixture api)
{
    [Fact]
    public async Task Health_follows_the_state_of_redis()
    {
        var client = api.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);

        await api.PauseRedisAsync();
        try
        {
            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/health")).StatusCode);
        }
        finally
        {
            await api.ResumeRedisAsync();
        }
    }

    [Theory]
    [InlineData("172.30.0.5", "https")]
    [InlineData("203.0.113.9", "http")]
    public async Task Forwarded_scheme_is_used_only_from_the_trusted_network(string sender, string expectedScheme)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(new
        {
            name = "Visitor",
            email = $"{Guid.NewGuid():N}@example.test",
            password = ApiFixture.Password
        });

        var context = await api.Server.SendAsync(request =>
        {
            request.Connection.RemoteIpAddress = IPAddress.Parse(sender);
            request.Request.Method = "POST";
            request.Request.Scheme = "http";
            request.Request.Host = new("app.example.test");
            request.Request.Path = "/api/users/register";
            request.Request.Headers["X-Forwarded-Proto"] = "https";
            request.Request.ContentType = "application/json";
            request.Request.ContentLength = body.Length;
            request.Request.Body = new MemoryStream(body);
        });

        Assert.StartsWith($"{expectedScheme}://", context.Response.Headers.Location.ToString());
    }
}
