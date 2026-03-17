using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using FlowCare.Application.Slots.Queries.ListAvailableSlots;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Slots.Commands.UpdateSlot;

public class UpdateSlotCommandHandler(
    IAppDbContext context,
    ICurrentUserService currentUser,
    IAuditService auditService
) : IRequestHandler<UpdateSlotCommand, SlotDto>
{
    private readonly IAppDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;
    private readonly IAuditService _auditService = auditService;

    public async Task<SlotDto> Handle(UpdateSlotCommand command, CancellationToken ct)
    {
        var slot = await _context
            .Slots.Include(s => s.ServiceType)
            .Include(s => s.Staff)
            .FirstOrDefaultAsync(s => s.Id == command.Id, ct);

        if (slot == null)
            throw new NotFoundException("Slot", command.Id);

        BranchAccessGuard.Enforce(_currentUser, slot.BranchId);

        if (command.StartAt.HasValue || command.EndAt.HasValue)
        {
            var isBooked = await _context.Appointments.AnyAsync(
                a => a.SlotId == slot.Id && a.Status != AppointmentStatus.CANCELLED,
                ct
            );
            if (isBooked)
                throw new ConflictException("Cannot change time of a booked slot");
        }

        if (command.StaffId != null)
            slot.StaffId = command.StaffId;
        if (command.StartAt.HasValue)
            slot.StartAt = command.StartAt.Value;
        if (command.EndAt.HasValue)
            slot.EndAt = command.EndAt.Value;
        if (command.Capacity.HasValue)
            slot.Capacity = command.Capacity.Value;
        if (command.IsActive.HasValue)
            slot.IsActive = command.IsActive.Value;

        // Check for overlapping slots if time or staff changed
        if (
            slot.StaffId != null
            && (command.StartAt.HasValue || command.EndAt.HasValue || command.StaffId != null)
        )
        {
            var hasOverlap = await _context
                .Slots.Where(s =>
                    s.Id != slot.Id
                    && s.StaffId == slot.StaffId
                    && s.BranchId == slot.BranchId
                    && s.StartAt < slot.EndAt
                    && s.EndAt > slot.StartAt
                )
                .AnyAsync(ct);

            if (hasOverlap)
            {
                throw new ConflictException(
                    $"Staff '{slot.StaffId}' already has a slot that overlaps with {slot.StartAt:HH:mm} - {slot.EndAt:HH:mm}"
                );
            }
        }

        await _context.SaveChangesAsync(ct);

        await _auditService.LogAsync(
            AuditActionType.SLOT_UPDATED,
            _currentUser.UserId!,
            _currentUser.Role!.ToString()!,
            "SLOT",
            slot.Id,
            slot.BranchId,
            new { slot_id = slot.Id },
            ct
        );

        return new SlotDto
        {
            Id = slot.Id,
            BranchId = slot.BranchId,
            ServiceTypeId = slot.ServiceTypeId,
            ServiceTypeName = slot.ServiceType.Name,
            StaffId = slot.StaffId,
            StaffName = slot.Staff?.FullName,
            StartAt = slot.StartAt,
            EndAt = slot.EndAt,
            Capacity = slot.Capacity,
            IsAvailable = true,
        };
    }
}
