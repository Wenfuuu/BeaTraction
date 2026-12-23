using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using BeaTraction.Application.DTOs.Users.Response;
using BeaTraction.Application.Interfaces;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace BeaTraction.Tests;

public class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string Password = "test-password";
    private const string AdminEmail = "admin@example.test";

    private readonly string _adminPassword = Guid.NewGuid().ToString();

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:17")
        .Build();

    private readonly IContainer _redis = new ContainerBuilder()
        .WithImage("redis:7")
        .WithPortBinding(6379, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilCommandIsCompleted("redis-cli", "ping"))
        .Build();

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync());

        var database = new Npgsql.NpgsqlConnectionStringBuilder(_postgres.GetConnectionString());
        SetEnvironment("DB_HOST", database.Host);
        SetEnvironment("DB_PORT", database.Port.ToString());
        SetEnvironment("POSTGRES_DB", database.Database);
        SetEnvironment("POSTGRES_USER", database.Username);
        SetEnvironment("POSTGRES_PASSWORD", database.Password);
        SetEnvironment("REDIS_HOST", _redis.Hostname);
        SetEnvironment("REDIS_PORT", _redis.GetMappedPublicPort(6379).ToString());
        SetEnvironment("ADMIN_EMAIL", AdminEmail);
        SetEnvironment("ADMIN_PASSWORD", _adminPassword);
        SetEnvironment("JWT_SECRET", Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
            services.AddSingleton<IMinioService, FakeImageStorage>());
    }

    public async Task<(HttpClient Client, UserDto User)> SignUpAsync()
    {
        var email = $"{Guid.NewGuid():N}@example.test";
        var response = await CreateClient().PostAsJsonAsync("/api/users/register", new
        {
            name = "Visitor",
            email,
            password = Password
        });
        response.EnsureSuccessStatusCode();

        return await LogInAsync(email, Password);
    }

    public Task<(HttpClient Client, UserDto User)> LogInAsAdminAsync() =>
        LogInAsync(AdminEmail, _adminPassword);

    private async Task<(HttpClient Client, UserDto User)> LogInAsync(string email, string password)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/users/login", new { email, password });
        response.EnsureSuccessStatusCode();

        var login = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return (client, login.User);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await Task.WhenAll(_postgres.DisposeAsync().AsTask(), _redis.DisposeAsync().AsTask());
    }

    private static void SetEnvironment(string name, string? value) =>
        Environment.SetEnvironmentVariable(name, value);
}

[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "api";
}
