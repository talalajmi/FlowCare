using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Appointments.Queries.GetAppointmentDetails;

public class GetAppointmentDetailsQueryHandler(
    IAppDbContext context,
    ICurrentUserService currentUser
) : IRequestHandler<GetAppointmentDetailsQuery, AppointmentDetailDto>
{
    private readonly IAppDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;

    public async Task<AppointmentDetailDto> Handle(
        GetAppointmentDetailsQuery request,
        CancellationToken ct
    )
    {
        var appointment = await _context
            .Appointments.Include(a => a.Slot)
            .Include(a => a.Branch)
            .Include(a => a.ServiceType)
            .Include(a => a.Staff)
            .Include(a => a.Customer)
            .FirstOrDefaultAsync(a => a.Id == request.Id, ct);

        if (appointment == null)
            throw new NotFoundException("Appointment", request.Id);

        if (_currentUser.Role == RoleType.CUSTOMER && appointment.CustomerId != _currentUser.UserId)
            throw new ForbiddenException("You do not have permission to view this appointment");

        return new AppointmentDetailDto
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
            AttachmentUrl =
                appointment.AttachmentPath != null
                    ? $"/api/appointments/{appointment.Id}/attachment"
                    : null,
        };
    }
}
