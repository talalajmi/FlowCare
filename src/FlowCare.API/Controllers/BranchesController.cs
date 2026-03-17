using FlowCare.Application.Branches.Queries.ListBranches;
using FlowCare.Application.ServiceTypes.Queries.ListServicesByBranch;
using FlowCare.Application.Slots.Queries.ListAvailableSlots;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowCare.API.Controllers;

[Route("api/v1/branches")]
public class BranchesController(IMediator mediator) : BaseController
{
    private readonly IMediator _mediator = mediator;

    /// <summary>
    /// Lists all active branches with pagination and search.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        [FromQuery] string? term = null
    )
    {
        var result = await _mediator.Send(
            new ListBranchesQuery
            {
                Page = page,
                Size = size,
                Term = term,
            }
        );
        return PagedResponse(result.Results, result.Total, result.Page, result.Size);
    }

    /// <summary>
    /// Lists active services offered at a specific branch.
    /// </summary>
    [HttpGet("{branchId}/services")]
    [AllowAnonymous]
    public async Task<IActionResult> ListServices(
        string branchId,
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        [FromQuery] string? term = null
    )
    {
        var result = await _mediator.Send(
            new ListServicesByBranchQuery
            {
                BranchId = branchId,
                Page = page,
                Size = size,
                Term = term,
            }
        );
        return PagedResponse(result.Results, result.Total, result.Page, result.Size);
    }

    /// <summary>
    /// Lists available time slots for a branch, optionally filtered by service type and date.
    /// </summary>
    [HttpGet("{branchId}/slots")]
    [AllowAnonymous]
    public async Task<IActionResult> ListSlots(
        string branchId,
        [FromQuery] string? serviceTypeId = null,
        [FromQuery] DateOnly? date = null,
        [FromQuery] int page = 1,
        [FromQuery] int size = 20
    )
    {
        var result = await _mediator.Send(
            new ListAvailableSlotsQuery
            {
                BranchId = branchId,
                ServiceTypeId = serviceTypeId,
                Date = date,
                Page = page,
                Size = size,
            }
        );
        return PagedResponse(result.Results, result.Total, result.Page, result.Size);
    }
}
