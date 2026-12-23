using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BeaTraction.Application.DTOs.Attractions.Response;

namespace BeaTraction.Tests;

[Collection(ApiCollection.Name)]
public class ImageTests(ApiFixture api)
{
    private static readonly HttpClient Browser = new();

    [Fact]
    public async Task Image_is_only_readable_through_the_signed_link()
    {
        var (admin, _) = await api.LogInAsAdminAsync();
        var image = new byte[] { 1, 2, 3 };
        var created = await SaveAsync(admin, HttpMethod.Post, "/api/attractions", image);

        var attraction = await admin.GetFromJsonAsync<AttractionDto>($"/api/attractions/{created.Id}");
        var signed = await Browser.GetAsync(attraction!.ImageUrl);
        var unsigned = await Browser.GetAsync(attraction.ImageUrl!.Split('?')[0]);

        Assert.Equal(image, await signed.Content.ReadAsByteArrayAsync());
        Assert.Equal("image/png", signed.Content.Headers.ContentType!.MediaType);
        Assert.Equal(HttpStatusCode.Forbidden, unsigned.StatusCode);
    }

    [Fact]
    public async Task Replacing_an_image_removes_the_old_one()
    {
        var (admin, _) = await api.LogInAsAdminAsync();
        var before = await SaveAsync(admin, HttpMethod.Post, "/api/attractions", [1]);

        var after = await SaveAsync(admin, HttpMethod.Put, $"/api/attractions/{before.Id}", [2]);

        Assert.Equal(HttpStatusCode.NotFound, (await Browser.GetAsync(before.ImageUrl)).StatusCode);
        Assert.Equal([2], await Browser.GetByteArrayAsync(after.ImageUrl));
    }

    [Fact]
    public async Task Attraction_without_an_image_has_no_link()
    {
        var (admin, _) = await api.LogInAsAdminAsync();

        var attraction = await SaveAsync(admin, HttpMethod.Post, "/api/attractions", image: null);

        Assert.Null(attraction.ImageUrl);
    }

    private static async Task<AttractionDto> SaveAsync(
        HttpClient admin, HttpMethod method, string path, byte[]? image)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent("Carousel"), "Name" },
            { new StringContent("With horses"), "Description" },
            { new StringContent("5"), "Capacity" }
        };
        if (image != null)
        {
            var file = new ByteArrayContent(image);
            file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            form.Add(file, "Image", "carousel.png");
        }

        var response = await admin.SendAsync(new HttpRequestMessage(method, path) { Content = form });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AttractionDto>())!;
    }
}
