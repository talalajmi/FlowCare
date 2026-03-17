using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Appointments.Commands.RescheduleAppointment;

public class RescheduleAppointmentCommandHandler(
    IAppDbContext context,
    ICurrentUserService currentUser,
    IAuditService auditService
) : IRequestHandler<RescheduleAppointmentCommand, AppointmentDto>
{
    private readonly IAppDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;
    private readonly IAuditService _auditService = auditService;

    public async Task<AppointmentDto> Handle(
        RescheduleAppointmentCommand command,
        CancellationToken ct
    )
    {
        var appointment = await _context
            .Appointments.Include(a => a.Slot)
            .Include(a => a.Branch)
            .Include(a => a.ServiceType)
            .Include(a => a.Staff)
            .Include(a => a.Customer)
            .FirstOrDefaultAsync(a => a.Id == command.Id, ct);

        if (appointment == null)
            throw new NotFoundException("Appointment", command.Id);

        if (appointment.CustomerId != _currentUser.UserId)
            throw new ForbiddenException(
                "You do not have permission to reschedule this appointment"
            );

        if (appointment.Status != AppointmentStatus.BOOKED)
            throw new ConflictException(
                $"Cannot reschedule appointment with status '{appointment.Status}'"
            );

        // Rate limit: max 2 reschedules per appointment
        var rescheduleCount = await _context
            .AuditLogs.Where(a =>
                a.EntityType == "APPOINTMENT"
                && a.EntityId == command.Id
                && a.ActionType == AuditActionType.APPOINTMENT_RESCHEDULED
            )
            .CountAsync(ct);

        if (rescheduleCount >= 2)
        {
            throw new RateLimitExceededException(
                "This appointment can only be rescheduled up to 2 times"
            );
        }

        var newSlot = await _context
            .Slots.Include(s => s.ServiceType)
            .Include(s => s.Branch)
            .Include(s => s.Staff)
            .FirstOrDefaultAsync(s => s.Id == command.NewSlotId, ct);

        if (newSlot == null)
            throw new NotFoundException("Slot", command.NewSlotId);

        if (!newSlot.IsActive)
            throw new ConflictException("New slot is not active");

        var isBooked = await _context.Appointments.AnyAsync(
            a => a.SlotId == command.NewSlotId && a.Status != AppointmentStatus.CANCELLED,
            ct
        );

        if (isBooked)
            throw new ConflictException("New slot is already booked");

        if (newSlot.BranchId != appointment.BranchId)
            throw new ConflictException("Cannot reschedule to a slot in a different branch");

        var oldSlotId = appointment.SlotId;
        appointment.SlotId = newSlot.Id;
        appointment.ServiceTypeId = newSlot.ServiceTypeId;
        appointment.StaffId = newSlot.StaffId;

        await _context.SaveChangesAsync(ct);

        await _auditService.LogAsync(
            AuditActionType.APPOINTMENT_RESCHEDULED,
            _currentUser.UserId!,
            _currentUser.Role!.ToString()!,
            "APPOINTMENT",
            appointment.Id,
            appointment.BranchId,
            new { old_slot_id = oldSlotId, new_slot_id = newSlot.Id },
            ct
        );

        return new AppointmentDto
        {
            Id = appointment.Id,
            SlotId = appointment.SlotId,
            CustomerId = appointment.CustomerId,
            CustomerName = appointment.Customer.FullName,
            BranchId = appointment.BranchId,
            BranchName = newSlot.Branch.Name,
            ServiceTypeId = appointment.ServiceTypeId,
            ServiceTypeName = newSlot.ServiceType.Name,
            StaffId = appointment.StaffId,
            StaffName = newSlot.Staff?.FullName,
            Status = appointment.Status.ToString(),
            Notes = appointment.Notes,
            HasAttachment = appointment.AttachmentPath != null,
            QueueNumber = appointment.QueueNumber,
            StartAt = newSlot.StartAt,
            EndAt = newSlot.EndAt,
            CreatedAt = appointment.CreatedAt,
        };
    }
}
