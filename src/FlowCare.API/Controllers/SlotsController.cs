using FlowCare.API.Filters;
using FlowCare.Application.Slots.Commands.CreateSlot;
using FlowCare.Application.Slots.Commands.SoftDeleteSlot;
using FlowCare.Application.Slots.Commands.UpdateSlot;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace FlowCare.API.Controllers;

[Route("api/v1/slots")]
[AuthorizeRole(RoleType.BRANCH_MANAGER, RoleType.ADMIN)]
public class SlotsController(IMediator mediator) : BaseController
{
    private readonly IMediator _mediator = mediator;

    /// <summary>
    /// Creates one or more time slots for a branch.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSlotCommand command)
    {
        var result = await _mediator.Send(command);
        return CreatedResponse(result, $"{result.Count} slot(s) created");
    }

    /// <summary>
    /// Updates an existing slot's details.
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateSlotCommand command)
    {
        command.Id = id;
        var result = await _mediator.Send(command);
        return OkResponse(result, "Slot updated");
    }

    /// <summary>
    /// Soft-deletes a slot (can be recovered within the retention period).
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        await _mediator.Send(new SoftDeleteSlotCommand { Id = id });
        return NoContentResponse();
    }
}
