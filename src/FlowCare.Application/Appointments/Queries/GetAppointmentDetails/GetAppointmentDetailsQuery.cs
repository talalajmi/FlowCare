using MediatR;

namespace FlowCare.Application.Appointments.Queries.GetAppointmentDetails;

public record GetAppointmentDetailsQuery : IRequest<AppointmentDetailDto>
{
    public string Id { get; init; } = string.Empty;
}

public class AppointmentDetailDto : AppointmentDto
{
    public string? AttachmentUrl { get; set; }
}
