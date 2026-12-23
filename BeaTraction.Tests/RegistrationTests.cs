using System.Net;
using System.Net.Http.Json;
using BeaTraction.Application.DTOs.Attractions.Response;
using BeaTraction.Application.DTOs.Registrations.Response;
using BeaTraction.Application.DTOs.ScheduleAttractions.Response;
using BeaTraction.Application.DTOs.Schedules.Response;

namespace BeaTraction.Tests;

[Collection(ApiCollection.Name)]
public class RegistrationTests(ApiFixture api)
{
    [Fact]
    public async Task Registration_requires_login()
    {
        var response = await RegisterAsync(api.CreateClient(), Guid.NewGuid());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Registration_belongs_to_the_logged_in_user_even_if_the_body_names_another()
    {
        var (client, user) = await api.SignUpAsync();
        var (_, otherUser) = await api.SignUpAsync();

        var response = await RegisterAsync(client, await CreateSlotAsync(), otherUser.Id);

        var registration = await response.Content.ReadFromJsonAsync<RegistrationDto>();
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(user.Id, registration!.UserId);
    }

    [Fact]
    public async Task Another_user_cannot_see_or_delete_a_registration()
    {
        var (owner, _) = await api.SignUpAsync();
        var (stranger, _) = await api.SignUpAsync();
        var path = await RegisterAndGetPathAsync(owner);

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task Owner_can_delete_own_registration()
    {
        var (owner, _) = await api.SignUpAsync();
        var path = await RegisterAndGetPathAsync(owner);

        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task Admin_can_delete_any_registration()
    {
        var (owner, _) = await api.SignUpAsync();
        var (admin, _) = await api.LogInAsAdminAsync();
        var path = await RegisterAndGetPathAsync(owner);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync(path)).StatusCode);
    }

    private async Task<string> RegisterAndGetPathAsync(HttpClient client)
    {
        var response = await RegisterAsync(client, await CreateSlotAsync());
        var registration = await response.Content.ReadFromJsonAsync<RegistrationDto>();
        return $"/api/registrations/{registration!.Id}";
    }

    private static Task<HttpResponseMessage> RegisterAsync(
        HttpClient client, Guid scheduleAttractionId, Guid? userId = null) =>
        client.PostAsJsonAsync("/api/registrations", new
        {
            userId,
            scheduleAttractionId,
            registeredAt = DateTime.UtcNow
        });

    private async Task<Guid> CreateSlotAsync()
    {
        var (admin, _) = await api.LogInAsAdminAsync();

        var attraction = await ReadAsync<AttractionDto>(await admin.PostAsync("/api/attractions",
            new MultipartFormDataContent
            {
                { new StringContent("Ferris wheel"), "Name" },
                { new StringContent("Slow and high"), "Description" },
                { new StringContent("5"), "Capacity" }
            }));

        var schedule = await ReadAsync<ScheduleDto>(await admin.PostAsJsonAsync("/api/schedules", new
        {
            name = "Morning",
            startTime = DateTime.UtcNow.AddDays(1),
            endTime = DateTime.UtcNow.AddDays(1).AddHours(2)
        }));

        var slot = await ReadAsync<ScheduleAttractionDto>(await admin.PostAsJsonAsync("/api/scheduleattractions", new
        {
            scheduleId = schedule.Id,
            attractionId = attraction.Id
        }));

        return slot.Id;
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }
}
