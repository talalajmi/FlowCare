using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Appointments.Commands.UpdateAppointmentStatus;

public class UpdateAppointmentStatusCommandHandler(
    IAppDbContext context,
    ICurrentUserService currentUser,
    IAuditService auditService
) : IRequestHandler<UpdateAppointmentStatusCommand, AppointmentDto>
{
    private readonly IAppDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;
    private readonly IAuditService _auditService = auditService;

    public async Task<AppointmentDto> Handle(
        UpdateAppointmentStatusCommand command,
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

        BranchAccessGuard.Enforce(_currentUser, appointment.BranchId);

        if (_currentUser.Role == RoleType.STAFF && appointment.StaffId != _currentUser.UserId)
            throw new ForbiddenException(
                "You can only update status for your own assigned appointments"
            );

        var newStatus = Enum.Parse<AppointmentStatus>(command.Status);
        var oldStatus = appointment.Status;

        var validTransitions = new Dictionary<AppointmentStatus, AppointmentStatus[]>
        {
            [AppointmentStatus.BOOKED] =
            [
                AppointmentStatus.CHECKED_IN,
                AppointmentStatus.CANCELLED,
            ],
            [AppointmentStatus.CHECKED_IN] =
            [
                AppointmentStatus.COMPLETED,
                AppointmentStatus.NO_SHOW,
            ],
        };

        if (
            !validTransitions.TryGetValue(oldStatus, out var allowed)
            || !allowed.Contains(newStatus)
        )
            throw new ConflictException($"Cannot transition from '{oldStatus}' to '{newStatus}'");

        appointment.Status = newStatus;
        await _context.SaveChangesAsync(ct);

        await _auditService.LogAsync(
            AuditActionType.APPOINTMENT_STATUS_UPDATED,
            _currentUser.UserId!,
            _currentUser.Role!.ToString()!,
            "APPOINTMENT",
            appointment.Id,
            appointment.BranchId,
            new { old_status = oldStatus.ToString(), new_status = newStatus.ToString() },
            ct
        );

        return new AppointmentDto
        {
            Id = appointment.Id,
            SlotId = appointment.SlotId,
            CustomerId = appointment.CustomerId,
            CustomerName = appointment.Customer.FullName,
            BranchId = appointment.BranchId,
            BranchName = appointment.Branch.Name,
            ServiceTypeId = appointment.ServiceTypeId,
            ServiceTypeName = appointment.ServiceType.Name,
            StaffId = appointment.StaffId,
            StaffName = appointment.Staff?.FullName,
            Status = appointment.Status.ToString(),
            Notes = appointment.Notes,
            HasAttachment = appointment.AttachmentPath != null,
            QueueNumber = appointment.QueueNumber,
            StartAt = appointment.Slot?.StartAt ?? default,
            EndAt = appointment.Slot?.EndAt ?? default,
            CreatedAt = appointment.CreatedAt,
        };
    }
}
