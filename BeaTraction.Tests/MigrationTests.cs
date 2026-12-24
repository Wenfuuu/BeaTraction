using System.Net.Http.Json;
using BeaTraction.Application.DTOs.Attractions.Response;
using BeaTraction.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace BeaTraction.Tests;

[Collection(ApiCollection.Name)]
public class MigrationTests(ApiFixture api)
{
    [Fact]
    public void Migrations_match_the_model()
    {
        using var scope = api.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var snapshot = context.GetService<IMigrationsAssembly>().ModelSnapshot!.Model;
        var migratedModel = context.GetService<IModelRuntimeInitializer>()
            .Initialize(((IMutableModel)snapshot).FinalizeModel());
        var currentModel = context.GetService<IDesignTimeModel>().Model;

        var hasDifferences = context.GetService<IMigrationsModelDiffer>().HasDifferences(
            migratedModel.GetRelationalModel(), currentModel.GetRelationalModel());

        Assert.False(hasDifferences, "Run: dotnet ef migrations add <name>");
    }

    [Fact]
    public async Task Every_update_raises_the_row_version()
    {
        var (admin, _) = await api.LogInAsAdminAsync();
        var created = await SendAsync(admin, HttpMethod.Post, "/api/attractions", "Before");
        await SendAsync(admin, HttpMethod.Put, $"/api/attractions/{created.Id}", "After");
        await SendAsync(admin, HttpMethod.Put, $"/api/attractions/{created.Id}", "After again");

        using var scope = api.Services.CreateScope();
        var attraction = await scope.ServiceProvider.GetRequiredService<AppDbContext>()
            .Attractions.SingleAsync(a => a.Id == created.Id);

        Assert.Equal("After again", attraction.Name);
        Assert.Equal(3, attraction.RowVersion);
    }

    private static async Task<AttractionDto> SendAsync(
        HttpClient admin, HttpMethod method, string path, string name)
    {
        var response = await admin.SendAsync(new HttpRequestMessage(method, path)
        {
            Content = new MultipartFormDataContent
            {
                { new StringContent(name), "Name" },
                { new StringContent("Test"), "Description" },
                { new StringContent("5"), "Capacity" }
            }
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AttractionDto>())!;
    }
}
