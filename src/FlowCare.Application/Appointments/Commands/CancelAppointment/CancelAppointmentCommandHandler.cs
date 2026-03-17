using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Appointments.Commands.CancelAppointment;

public class CancelAppointmentCommandHandler(
    IAppDbContext context,
    ICurrentUserService currentUser,
    IAuditService auditService
) : IRequestHandler<CancelAppointmentCommand, AppointmentDto>
{
    private readonly IAppDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;
    private readonly IAuditService _auditService = auditService;

    public async Task<AppointmentDto> Handle(CancelAppointmentCommand command, CancellationToken ct)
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
            throw new ForbiddenException("You do not have permission to cancel this appointment");

        if (appointment.Status != AppointmentStatus.BOOKED)
            throw new ConflictException(
                $"Cannot cancel appointment with status '{appointment.Status}'"
            );

        appointment.Status = AppointmentStatus.CANCELLED;
        await _context.SaveChangesAsync(ct);

        await _auditService.LogAsync(
            AuditActionType.APPOINTMENT_CANCELLED,
            _currentUser.UserId!,
            _currentUser.Role!.ToString()!,
            "APPOINTMENT",
            appointment.Id,
            appointment.BranchId,
            null,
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
