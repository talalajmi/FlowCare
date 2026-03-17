using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;
using Minio;
using Minio.DataModel.Args;

namespace FlowCare.Infrastructure.Services;

public class MinioFileStorageService : IFileStorageService
{
    private readonly IMinioClient _minioClient;

    public MinioFileStorageService(IConfiguration configuration)
    {
        var endpoint = configuration["Minio:Endpoint"] ?? "localhost:9000";
        var accessKey = configuration["Minio:AccessKey"] ?? "minioadmin";
        var secretKey = configuration["Minio:SecretKey"] ?? "minioadmin";
        var useSsl = bool.Parse(configuration["Minio:UseSsl"] ?? "false");

        _minioClient = new MinioClient()
            .WithEndpoint(endpoint)
            .WithCredentials(accessKey, secretKey)
            .WithSSL(useSsl)
            .Build();
    }

    public async Task<string> UploadAsync(
        string bucket,
        string key,
        Stream stream,
        string contentType,
        CancellationToken ct
    )
    {
        var exists = await _minioClient.BucketExistsAsync(
            new BucketExistsArgs().WithBucket(bucket),
            ct
        );

        if (!exists)
            await _minioClient.MakeBucketAsync(new MakeBucketArgs().WithBucket(bucket), ct);

        await _minioClient.PutObjectAsync(
            new PutObjectArgs()
                .WithBucket(bucket)
                .WithObject(key)
                .WithStreamData(stream)
                .WithObjectSize(stream.Length)
                .WithContentType(contentType),
            ct
        );

        return key;
    }

    public async Task<(Stream Stream, string ContentType)> DownloadAsync(
        string bucket,
        string key,
        CancellationToken ct
    )
    {
        string? contentType = null;
        var memoryStream = new MemoryStream();

        try
        {
            await _minioClient.GetObjectAsync(
                new GetObjectArgs()
                    .WithBucket(bucket)
                    .WithObject(key)
                    .WithCallbackStream(
                        (stream, token) =>
                        {
                            stream.CopyTo(memoryStream);
                            return Task.CompletedTask;
                        }
                    ),
                ct
            );
        }
        catch (Minio.Exceptions.ObjectNotFoundException)
        {
            throw new NotFoundException("File", key);
        }

        // Stat to get content type
        try
        {
            var stat = await _minioClient.StatObjectAsync(
                new StatObjectArgs().WithBucket(bucket).WithObject(key),
                ct
            );
            contentType = stat.ContentType;
        }
        catch
        {
            contentType = "application/octet-stream";
        }

        memoryStream.Position = 0;
        return (memoryStream, contentType ?? "application/octet-stream");
    }

    public async Task DeleteAsync(string bucket, string key, CancellationToken ct)
    {
        await _minioClient.RemoveObjectAsync(
            new RemoveObjectArgs().WithBucket(bucket).WithObject(key),
            ct
        );
    }

    public async Task<bool> ExistsAsync(string bucket, string key, CancellationToken ct)
    {
        try
        {
            await _minioClient.StatObjectAsync(
                new StatObjectArgs().WithBucket(bucket).WithObject(key),
                ct
            );
            return true;
        }
        catch
        {
            return false;
        }
    }
}
