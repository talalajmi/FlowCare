using MediatR;

namespace FlowCare.Application.Appointments.Commands.CancelAppointment;

public record CancelAppointmentCommand : IRequest<AppointmentDto>
{
    public string Id { get; init; } = string.Empty;
}
