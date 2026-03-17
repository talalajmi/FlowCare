using MediatR;

namespace FlowCare.Application.Appointments.Commands.BookAppointment;

public class BookAppointmentCommand : IRequest<AppointmentDto>
{
    public string SlotId { get; set; } = string.Empty;
    public Stream? AttachmentStream { get; set; }
    public string? AttachmentFileName { get; set; }
    public string? AttachmentContentType { get; set; }
}
