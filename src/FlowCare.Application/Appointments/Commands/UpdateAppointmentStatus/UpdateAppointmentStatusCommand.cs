using MediatR;

namespace FlowCare.Application.Appointments.Commands.UpdateAppointmentStatus;

public class UpdateAppointmentStatusCommand : IRequest<AppointmentDto>
{
    public string Id { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}
