using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using BeaTraction.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace BeaTraction.Infrastructure.Services;

public class S3FileStorage : IFileStorage
{
    // Must outlive the 5 minute cache of the pages that contain these URLs.
    private static readonly TimeSpan UrlLifetime = TimeSpan.FromHours(1);

    private readonly ILogger<S3FileStorage> _logger;
    private readonly string _bucketName;
    private readonly string? _serviceUrl;
    private readonly string? _publicUrl;
    private readonly IAmazonS3 _client;
    private readonly IAmazonS3 _signingClient;

    public S3FileStorage(ILogger<S3FileStorage> logger)
    {
        _logger = logger;
        _bucketName = ReadSetting("S3_BUCKET_NAME")
            ?? throw new InvalidOperationException("S3_BUCKET_NAME is not configured");
        _serviceUrl = ReadSetting("S3_SERVICE_URL");
        _publicUrl = ReadSetting("S3_PUBLIC_URL") ?? _serviceUrl;

        _client = CreateClient(_serviceUrl);
        // The host is part of the signature, so links must be signed for the address the browser uses.
        _signingClient = _publicUrl == _serviceUrl ? _client : CreateClient(_publicUrl);
    }

    public async Task EnsureBucketExistsAsync()
    {
        // On AWS the bucket is provisioned separately and the app has no permission to create it.
        if (_serviceUrl == null)
        {
            return;
        }

        try
        {
            await _client.PutBucketAsync(_bucketName);
        }
        catch (AmazonS3Exception ex) when (ex.ErrorCode == "BucketAlreadyOwnedByYou")
        {
        }
    }

    public async Task<string> UploadFileAsync(Stream fileStream, string fileName, string contentType)
    {
        var key = $"{Guid.NewGuid()}{Path.GetExtension(fileName)}";

        try
        {
            await _client.PutObjectAsync(new PutObjectRequest
            {
                BucketName = _bucketName,
                Key = key,
                InputStream = fileStream,
                AutoCloseStream = false,
                ContentType = contentType
            });
        }
        catch (AmazonServiceException ex)
        {
            throw new InvalidOperationException($"Error uploading file: {ex.Message}", ex);
        }

        return key;
    }

    public async Task DeleteFileAsync(string key)
    {
        try
        {
            await _client.DeleteObjectAsync(_bucketName, key);
        }
        catch (AmazonServiceException ex)
        {
            _logger.LogWarning(ex, "Could not delete {Key}, it stays in the bucket", key);
        }
    }

    public string? GetFileUrl(string? key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return null;
        }

        return _signingClient.GetPreSignedURL(new GetPreSignedUrlRequest
        {
            BucketName = _bucketName,
            Key = key,
            Expires = DateTime.UtcNow.Add(UrlLifetime),
            Protocol = _publicUrl?.StartsWith("http://") == true ? Protocol.HTTP : Protocol.HTTPS
        });
    }

    private static AmazonS3Client CreateClient(string? url) => url == null
        ? new AmazonS3Client()
        : new AmazonS3Client(new AmazonS3Config
        {
            ServiceURL = url,
            ForcePathStyle = true,
            AuthenticationRegion = "us-east-1"
        });

    private static string? ReadSetting(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrEmpty(value) ? null : value;
    }
}
