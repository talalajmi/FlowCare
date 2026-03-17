using FlowCare.API.Filters;
using FlowCare.Application.Staff.Commands.AssignStaffToService;
using FlowCare.Application.Staff.Queries.ListStaff;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace FlowCare.API.Controllers;

[Route("api/v1/staff")]
[AuthorizeRole(RoleType.BRANCH_MANAGER, RoleType.ADMIN)]
public class StaffController(IMediator mediator) : BaseController
{
    private readonly IMediator _mediator = mediator;

    /// <summary>
    /// Lists staff members (managers see own branch only, admin sees all).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        [FromQuery] string? term = null
    )
    {
        var result = await _mediator.Send(
            new ListStaffQuery
            {
                Page = page,
                Size = size,
                Term = term,
            }
        );
        return PagedResponse(result.Results, result.Total, result.Page, result.Size);
    }

    /// <summary>
    /// Assigns service types to a staff member (full replace of existing assignments).
    /// </summary>
    [HttpPost("{staffId}/assign")]
    public async Task<IActionResult> Assign(string staffId, [FromBody] AssignRequest request)
    {
        var result = await _mediator.Send(
            new AssignStaffToServiceCommand
            {
                StaffId = staffId,
                ServiceTypeIds = request.ServiceTypeIds,
            }
        );
        return OkResponse(result, "Staff services assigned successfully");
    }
}

public class AssignRequest
{
    public List<string> ServiceTypeIds { get; set; } = [];
}
