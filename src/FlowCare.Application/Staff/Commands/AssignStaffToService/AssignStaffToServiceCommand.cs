using FlowCare.Application.Staff.Queries.ListStaff;
using MediatR;

namespace FlowCare.Application.Staff.Commands.AssignStaffToService;

public class AssignStaffToServiceCommand : IRequest<StaffDto>
{
    public string StaffId { get; set; } = string.Empty;
    public List<string> ServiceTypeIds { get; set; } = [];
}
