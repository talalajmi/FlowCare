using FlowCare.Domain.Enums;

namespace FlowCare.Application.Common.Interfaces;

public interface IAuditService
{
    Task LogAsync(
        AuditActionType actionType,
        string actorId,
        string actorRole,
        string entityType,
        string entityId,
        string? branchId,
        object? metadata,
        CancellationToken ct
    );
}
