using FlowCare.Application.Common.Models;
using MediatR;

namespace FlowCare.Application.Appointments.Queries.ListAppointments;

public record ListAppointmentsQuery : IRequest<PagedResult<AppointmentDto>>
{
    public int Page { get; init; } = 1;
    public int Size { get; init; } = 20;
    public string? Term { get; init; }
}
