using FlowCare.API.Filters;
using FlowCare.Application.Appointments.Commands.BookAppointment;
using FlowCare.Application.Appointments.Commands.CancelAppointment;
using FlowCare.Application.Appointments.Commands.RescheduleAppointment;
using FlowCare.Application.Appointments.Commands.UpdateAppointmentStatus;
using FlowCare.Application.Appointments.Queries.GetAppointmentDetails;
using FlowCare.Application.Appointments.Queries.ListAppointments;
using FlowCare.Application.Appointments.Queries.ListMyAppointments;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.API.Controllers;

[Route("api/v1/appointments")]
[AuthorizeRole(RoleType.CUSTOMER, RoleType.STAFF, RoleType.BRANCH_MANAGER, RoleType.ADMIN)]
public class AppointmentsController(
    IMediator mediator,
    IAppDbContext context,
    IFileStorageService fileService
) : BaseController
{
    private readonly IMediator _mediator = mediator;
    private readonly IAppDbContext _context = context;
    private readonly IFileStorageService _fileService = fileService;

    /// <summary>
    /// Books a new appointment for the authenticated customer.
    /// </summary>
    [HttpPost]
    [AuthorizeRole(RoleType.CUSTOMER)]
    public async Task<IActionResult> Book([FromForm] BookAppointmentRequest request)
    {
        var command = new BookAppointmentCommand { SlotId = request.SlotId };

        if (request.Attachment != null)
        {
            if (request.Attachment.Length > 5 * 1024 * 1024)
                return BadRequestResponse([
                    new FieldError
                    {
                        Field = "Attachment",
                        Message = "Attachment must be less than 5MB",
                    },
                ]);

            var allowed = new[] { "image/jpeg", "image/png", "image/jpg", "application/pdf" };
            if (!allowed.Contains(request.Attachment.ContentType.ToLower()))
                return BadRequestResponse([
                    new FieldError
                    {
                        Field = "Attachment",
                        Message = "Allowed types: JPEG, PNG, PDF",
                    },
                ]);

            command.AttachmentStream = request.Attachment.OpenReadStream();
            command.AttachmentFileName = request.Attachment.FileName;
            command.AttachmentContentType = request.Attachment.ContentType;
        }

        var result = await _mediator.Send(command);
        return CreatedResponse(result, "Appointment booked successfully");
    }

    /// <summary>
    /// Lists all appointments for the authenticated customer.
    /// </summary>
    [HttpGet("mine")]
    [AuthorizeRole(RoleType.CUSTOMER)]
    public async Task<IActionResult> ListMine(
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        [FromQuery] string? term = null
    )
    {
        var result = await _mediator.Send(
            new ListMyAppointmentsQuery
            {
                Page = page,
                Size = size,
                Term = term,
            }
        );
        return PagedResponse(result.Results, result.Total, result.Page, result.Size);
    }

    /// <summary>
    /// Gets appointment details by ID.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id)
    {
        var result = await _mediator.Send(new GetAppointmentDetailsQuery { Id = id });
        return OkResponse(result);
    }

    /// <summary>
    /// Cancels the authenticated customer's appointment.
    /// </summary>
    [HttpPut("{id}/cancel")]
    [AuthorizeRole(RoleType.CUSTOMER)]
    public async Task<IActionResult> Cancel(string id)
    {
        var result = await _mediator.Send(new CancelAppointmentCommand { Id = id });
        return OkResponse(result, "Appointment cancelled successfully");
    }

    /// <summary>
    /// Reschedules the authenticated customer's appointment to a new slot.
    /// </summary>
    [HttpPut("{id}/reschedule")]
    [AuthorizeRole(RoleType.CUSTOMER)]
    public async Task<IActionResult> Reschedule(string id, [FromBody] RescheduleRequest request)
    {
        var result = await _mediator.Send(
            new RescheduleAppointmentCommand { Id = id, NewSlotId = request.NewSlotId }
        );
        return OkResponse(result, "Appointment rescheduled successfully");
    }

    /// <summary>
    /// Lists all appointments (role-scoped: staff sees own branch, managers see own branch, admin sees all).
    /// </summary>
    [HttpGet]
    [AuthorizeRole(RoleType.STAFF, RoleType.BRANCH_MANAGER, RoleType.ADMIN)]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        [FromQuery] string? term = null
    )
    {
        var result = await _mediator.Send(
            new ListAppointmentsQuery
            {
                Page = page,
                Size = size,
                Term = term,
            }
        );
        return PagedResponse(result.Results, result.Total, result.Page, result.Size);
    }

    /// <summary>
    /// Updates the status of an appointment (e.g. CHECKED_IN, COMPLETED, NO_SHOW).
    /// </summary>
    [HttpPut("{id}/status")]
    [AuthorizeRole(RoleType.STAFF, RoleType.BRANCH_MANAGER, RoleType.ADMIN)]
    public async Task<IActionResult> UpdateStatus(string id, [FromBody] UpdateStatusRequest request)
    {
        var result = await _mediator.Send(
            new UpdateAppointmentStatusCommand { Id = id, Status = request.Status }
        );
        return OkResponse(result, "Appointment status updated");
    }

    /// <summary>
    /// Downloads the file attachment for an appointment.
    /// </summary>
    [HttpGet("{id}/attachment")]
    [AuthorizeRole(RoleType.CUSTOMER, RoleType.STAFF, RoleType.BRANCH_MANAGER, RoleType.ADMIN)]
    public async Task<IActionResult> DownloadAttachment(string id)
    {
        var appointment = await _context.Appointments.FirstOrDefaultAsync(a => a.Id == id);
        if (appointment == null)
            return NotFoundResponse("Appointment not found");

        var currentUser = HttpContext.RequestServices.GetRequiredService<ICurrentUserService>();
        if (currentUser.Role == RoleType.CUSTOMER && appointment.CustomerId != currentUser.UserId)
            return ForbiddenResponse("You can only access your own appointment attachments");
        if (currentUser.Role == RoleType.STAFF || currentUser.Role == RoleType.BRANCH_MANAGER)
            BranchAccessGuard.Enforce(currentUser, appointment.BranchId);

        if (string.IsNullOrEmpty(appointment.AttachmentPath))
            return NotFoundResponse("This appointment has no attachment");

        var result = await _fileService.DownloadAsync(
            StorageBuckets.AppointmentAttachments,
            appointment.AttachmentPath,
            HttpContext.RequestAborted
        );
        return File(result.Stream, result.ContentType);
    }
}

public class BookAppointmentRequest
{
    public string SlotId { get; set; } = string.Empty;
    public IFormFile? Attachment { get; set; }
}

public class RescheduleRequest
{
    public string NewSlotId { get; set; } = string.Empty;
}

public class UpdateStatusRequest
{
    public string Status { get; set; } = string.Empty;
}
