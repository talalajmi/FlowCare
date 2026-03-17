namespace FlowCare.Application.Common.Interfaces;

public interface IFileStorageService
{
    Task<string> UploadAsync(
        string bucket,
        string key,
        Stream stream,
        string contentType,
        CancellationToken ct
    );
    Task<(Stream Stream, string ContentType)> DownloadAsync(
        string bucket,
        string key,
        CancellationToken ct
    );
    Task DeleteAsync(string bucket, string key, CancellationToken ct);
    Task<bool> ExistsAsync(string bucket, string key, CancellationToken ct);
}

public static class StorageBuckets
{
    public const string CustomerIds = "customer-ids";
    public const string AppointmentAttachments = "appointment-attachments";
}
