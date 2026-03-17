using System.Text.Json;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using FlowCare.Domain.Entities;
using FlowCare.Domain.Enums;
using FlowCare.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace FlowCare.Infrastructure.Services;

public class AuditService(IServiceScopeFactory scopeFactory) : IAuditService
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;

    public async Task LogAsync(
        AuditActionType actionType,
        string actorId,
        string actorRole,
        string entityType,
        string entityId,
        string? branchId = null,
        object? metadata = null,
        CancellationToken ct = default
    )
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var auditLog = new AuditLog
        {
            Id = IdGenerator.NewAuditLogId(),
            ActionType = actionType,
            ActorId = actorId,
            ActorRole = actorRole,
            EntityType = entityType,
            EntityId = entityId,
            BranchId = branchId,
            Metadata = metadata != null ? JsonSerializer.Serialize(metadata) : null,
            Timestamp = DateTimeOffset.UtcNow,
        };

        context.AuditLogs.Add(auditLog);
        await context.SaveChangesAsync(ct);
    }
}
