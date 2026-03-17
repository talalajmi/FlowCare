namespace FlowCare.Application.Common.Interfaces;

public class CleanupResult
{
    public int DeletedCount { get; set; }
    public List<string> DeletedSlotIds { get; set; } = [];
}

public interface ISlotCleanupService
{
    Task<CleanupResult> CleanupExpiredSlotsAsync(
        string actorId,
        string actorRole,
        CancellationToken ct = default
    );
}
