using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using BeaTraction.Application.DTOs.Users.Response;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace BeaTraction.Tests;

public class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Password = "test-password";
    private const string AdminEmail = "admin@example.test";
    private const string DatabasePassword = "semi;colon='quote'";
    private const string StorageKey = "test-storage";

    private readonly string _adminPassword = Guid.NewGuid().ToString();

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:17")
        .WithPassword(DatabasePassword)
        .Build();

    private readonly IContainer _redis = new ContainerBuilder()
        .WithImage("redis:7")
        .WithPortBinding(6379, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilCommandIsCompleted("redis-cli", "ping"))
        .Build();

    private readonly IContainer _minio = new ContainerBuilder()
        .WithImage("cgr.dev/chainguard/minio:latest")
        .WithEnvironment("MINIO_ROOT_USER", StorageKey)
        .WithEnvironment("MINIO_ROOT_PASSWORD", StorageKey)
        .WithCommand("server", "/tmp")
        .WithPortBinding(9000, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(request =>
            request.ForPort(9000).ForPath("/minio/health/live")))
        .Build();

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync(), _minio.StartAsync());

        SetEnvironment("DB_HOST", _postgres.Hostname);
        SetEnvironment("DB_PORT", _postgres.GetMappedPublicPort(5432).ToString());
        SetEnvironment("POSTGRES_DB", "postgres");
        SetEnvironment("POSTGRES_USER", "postgres");
        SetEnvironment("POSTGRES_PASSWORD", DatabasePassword);
        SetEnvironment("REDIS_HOST", _redis.Hostname);
        SetEnvironment("REDIS_PORT", _redis.GetMappedPublicPort(6379).ToString());
        SetEnvironment("S3_BUCKET_NAME", "images");
        SetEnvironment("S3_SERVICE_URL", $"http://{_minio.Hostname}:{_minio.GetMappedPublicPort(9000)}");
        SetEnvironment("AWS_ACCESS_KEY_ID", StorageKey);
        SetEnvironment("AWS_SECRET_ACCESS_KEY", StorageKey);
        SetEnvironment("TRUSTED_PROXY_NETWORK", "172.30.0.0/16");
        SetEnvironment("ADMIN_EMAIL", AdminEmail);
        SetEnvironment("ADMIN_PASSWORD", _adminPassword);
        SetEnvironment("JWT_SECRET", Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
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

    public Task PauseRedisAsync() => _redis.PauseAsync();

    public Task ResumeRedisAsync() => _redis.UnpauseAsync();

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
        await Task.WhenAll(
            _postgres.DisposeAsync().AsTask(),
            _redis.DisposeAsync().AsTask(),
            _minio.DisposeAsync().AsTask());
    }

    private static void SetEnvironment(string name, string? value) =>
        Environment.SetEnvironmentVariable(name, value);
}

[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "api";
}
