using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using FlowCare.Domain.Entities;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Appointments.Commands.BookAppointment;

public class BookAppointmentCommandHandler(
    IAppDbContext context,
    ICurrentUserService currentUser,
    IFileStorageService fileStorage,
    IAuditService auditService
) : IRequestHandler<BookAppointmentCommand, AppointmentDto>
{
    private readonly IAppDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;
    private readonly IFileStorageService _fileStorage = fileStorage;
    private readonly IAuditService _auditService = auditService;

    public async Task<AppointmentDto> Handle(BookAppointmentCommand command, CancellationToken ct)
    {
        // Rate limit: max 3 bookings per customer per day
        var currentUserId = _currentUser.UserId!;
        var today = DateTimeOffset.UtcNow.Date;
        var todayEnd = today.AddDays(1);
        var bookingsToday = await _context
            .Appointments.Where(a =>
                a.CustomerId == currentUserId
                && a.CreatedAt >= today
                && a.CreatedAt < todayEnd
                && a.Status != AppointmentStatus.CANCELLED
            )
            .CountAsync(ct);

        if (bookingsToday >= 3)
        {
            throw new RateLimitExceededException("You can only book up to 3 appointments per day");
        }

        var slot = await _context
            .Slots.Include(s => s.ServiceType)
            .Include(s => s.Branch)
            .Include(s => s.Staff)
            .FirstOrDefaultAsync(s => s.Id == command.SlotId, ct);

        if (slot == null)
            throw new NotFoundException("Slot", command.SlotId);

        if (!slot.IsActive)
            throw new ConflictException("Slot is not active");

        var isBooked = await _context.Appointments.AnyAsync(
            a => a.SlotId == command.SlotId && a.Status != AppointmentStatus.CANCELLED,
            ct
        );

        if (isBooked)
            throw new ConflictException("Slot is already booked");

        var appointmentId = IdGenerator.NewAppointmentId();
        string? attachmentPath = null;

        if (
            command.AttachmentStream != null
            && command.AttachmentFileName != null
            && command.AttachmentContentType != null
        )
        {
            var key = $"{appointmentId}/{command.AttachmentFileName}";
            await _fileStorage.UploadAsync(
                StorageBuckets.AppointmentAttachments,
                key,
                command.AttachmentStream,
                command.AttachmentContentType,
                ct
            );
            attachmentPath = key;
        }

        var queueNumber =
            await _context
                .Appointments.Where(a => a.BranchId == slot.BranchId && a.CreatedAt.Date == today)
                .CountAsync(ct) + 1;

        var appointment = new Appointment
        {
            Id = appointmentId,
            SlotId = slot.Id,
            CustomerId = _currentUser.UserId!,
            BranchId = slot.BranchId,
            ServiceTypeId = slot.ServiceTypeId,
            StaffId = slot.StaffId,
            Status = AppointmentStatus.BOOKED,
            AttachmentPath = attachmentPath,
            QueueNumber = queueNumber,
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync(ct);

        await _auditService.LogAsync(
            AuditActionType.APPOINTMENT_BOOKED,
            _currentUser.UserId!,
            _currentUser.Role!.ToString()!,
            "APPOINTMENT",
            appointment.Id,
            slot.BranchId,
            new
            {
                slot_id = slot.Id,
                branch_id = slot.BranchId,
                service_type_id = slot.ServiceTypeId,
            },
            ct
        );

        return new AppointmentDto
        {
            Id = appointment.Id,
            SlotId = appointment.SlotId,
            CustomerId = appointment.CustomerId,
            CustomerName = string.Empty, // not loaded here
            BranchId = slot.BranchId,
            BranchName = slot.Branch.Name,
            ServiceTypeId = slot.ServiceTypeId,
            ServiceTypeName = slot.ServiceType.Name,
            StaffId = slot.StaffId,
            StaffName = slot.Staff?.FullName,
            Status = appointment.Status.ToString(),
            Notes = appointment.Notes,
            HasAttachment = attachmentPath != null,
            QueueNumber = appointment.QueueNumber,
            StartAt = slot.StartAt,
            EndAt = slot.EndAt,
            CreatedAt = appointment.CreatedAt,
        };
    }
}
