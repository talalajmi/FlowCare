using FlowCare.Application.Queue.Queries.GetQueuePosition;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowCare.API.Controllers;

[Route("api/v1/queue")]
public class QueueController(IMediator mediator) : BaseController
{
    private readonly IMediator _mediator = mediator;

    /// <summary>
    /// Gets the live queue position and status for a branch.
    /// </summary>
    [HttpGet("{branchId}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPosition(string branchId)
    {
        var result = await _mediator.Send(new GetQueuePositionQuery { BranchId = branchId });
        return OkResponse(result);
    }
}
