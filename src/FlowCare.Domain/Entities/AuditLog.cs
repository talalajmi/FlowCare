using FlowCare.Domain.Enums;

namespace FlowCare.Domain.Entities;

public class AuditLog
{
    public string Id { get; set; } = string.Empty;
    public AuditActionType ActionType { get; set; }
    public string ActorId { get; set; } = string.Empty;
    public string ActorRole { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string? BranchId { get; set; }
    public string? Metadata { get; set; }
    public DateTimeOffset Timestamp { get; set; }

    public User? Actor { get; set; }
    public Branch? Branch { get; set; }
}
