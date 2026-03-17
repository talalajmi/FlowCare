using FlowCare.Application.Common.Models;
using MediatR;

namespace FlowCare.Application.Admin.Queries.ListAuditLogs;

public record ListAuditLogsQuery : IRequest<PagedResult<AuditLogDto>>
{
    public int Page { get; init; } = 1;
    public int Size { get; init; } = 20;
    public string? Term { get; init; }
}

public class AuditLogDto
{
    public string Id { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty;
    public string ActorId { get; set; } = string.Empty;
    public string ActorRole { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string? BranchId { get; set; }
    public string? Metadata { get; set; }
    public DateTimeOffset Timestamp { get; set; }
}
