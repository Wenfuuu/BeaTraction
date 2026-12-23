using BeaTraction.Application.Interfaces;

namespace BeaTraction.Tests;

public class FakeImageStorage : IMinioService
{
    public Task<string> UploadFileAsync(Stream fileStream, string fileName, string contentType) =>
        Task.FromResult(fileName);

    public Task<Stream> DownloadFileAsync(string fileName) =>
        Task.FromResult<Stream>(new MemoryStream());

    public Task<bool> DeleteFileAsync(string fileName) => Task.FromResult(true);

    public Task<string> GetFileUrlAsync(string fileName) =>
        Task.FromResult($"http://images.test/{fileName}");

    public Task EnsureBucketExistsAsync() => Task.CompletedTask;
}
