using System.Text.Json;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using FlowCare.Domain.Entities;
using FlowCare.Domain.Enums;
using FlowCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FlowCare.Infrastructure.Services;

public class SlotCleanupService(AppDbContext context, ILogger<SlotCleanupService> logger)
    : ISlotCleanupService
{
    private readonly AppDbContext _context = context;
    private readonly ILogger<SlotCleanupService> _logger = logger;

    public async Task<CleanupResult> CleanupExpiredSlotsAsync(
        string actorId,
        string actorRole,
        CancellationToken ct = default
    )
    {
        var retentionConfig = await _context.SystemConfigs.FirstOrDefaultAsync(
            c => c.Key == SystemConfig.SoftDeleteRetentionDaysKey,
            ct
        );

        var retentionDays = int.TryParse(retentionConfig?.Value, out var days)
            ? days
            : int.Parse(SystemConfig.DefaultRetentionDays);

        var cutoff = DateTimeOffset.UtcNow.AddDays(-retentionDays);

        _logger.LogInformation(
            "Slot cleanup: retention={Days} days, cutoff={Cutoff}",
            retentionDays,
            cutoff
        );

        var expiredSlots = await _context
            .Slots.IgnoreQueryFilters()
            .Where(s => s.DeletedAt != null && s.DeletedAt < cutoff)
            .ToListAsync(ct);

        if (expiredSlots.Count == 0)
        {
            _logger.LogInformation("Slot cleanup: no expired slots found");
            return new CleanupResult { DeletedCount = 0 };
        }

        var slotIds = expiredSlots.Select(s => s.Id).ToList();

        // Nullify SlotId on related appointments (preserve history)
        var relatedAppointments = await _context
            .Appointments.Where(a => a.SlotId != null && slotIds.Contains(a.SlotId))
            .ToListAsync(ct);

        foreach (var appointment in relatedAppointments)
            appointment.SlotId = null;

        // Create audit log entries and remove slots
        foreach (var slot in expiredSlots)
        {
            _context.AuditLogs.Add(
                new AuditLog
                {
                    Id = IdGenerator.NewAuditLogId(),
                    ActionType = AuditActionType.SLOT_HARD_DELETED,
                    ActorId = actorId,
                    ActorRole = actorRole,
                    EntityType = "SLOT",
                    EntityId = slot.Id,
                    BranchId = slot.BranchId,
                    Metadata = JsonSerializer.Serialize(
                        new { deleted_at = slot.DeletedAt, retention_days = retentionDays }
                    ),
                    Timestamp = DateTimeOffset.UtcNow,
                }
            );

            _context.Slots.Remove(slot);
        }

        await _context.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Slot cleanup complete: hard-deleted {Count} slot(s)",
            slotIds.Count
        );

        return new CleanupResult { DeletedCount = slotIds.Count, DeletedSlotIds = slotIds };
    }
}
