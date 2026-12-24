namespace BeaTraction.Application.Interfaces;

public interface IFileStorage
{
    Task<string> UploadFileAsync(Stream fileStream, string fileName, string contentType);
    Task DeleteFileAsync(string key);
    string? GetFileUrl(string? key);
    Task EnsureBucketExistsAsync();
}
