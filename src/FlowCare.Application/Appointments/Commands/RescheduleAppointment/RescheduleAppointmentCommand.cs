using MediatR;

namespace FlowCare.Application.Appointments.Commands.RescheduleAppointment;

public class RescheduleAppointmentCommand : IRequest<AppointmentDto>
{
    public string Id { get; set; } = string.Empty;
    public string NewSlotId { get; set; } = string.Empty;
}
