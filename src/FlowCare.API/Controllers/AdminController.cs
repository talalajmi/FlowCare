using FlowCare.API.Filters;
using FlowCare.Application.Admin.Commands.ConfigureRetentionPeriod;
using FlowCare.Application.Admin.Commands.HardDeleteExpiredSlots;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace FlowCare.API.Controllers;

[Route("api/v1/admin")]
[AuthorizeRole(RoleType.ADMIN)]
public class AdminController(IMediator mediator) : BaseController
{
    private readonly IMediator _mediator = mediator;

    /// <summary>
    /// Configures the soft-delete retention period in days.
    /// </summary>
    [HttpPut("config/retention")]
    public async Task<IActionResult> ConfigureRetention(
        [FromBody] ConfigureRetentionRequest request
    )
    {
        var result = await _mediator.Send(
            new ConfigureRetentionPeriodCommand { Days = request.Days }
        );
        return OkResponse(result, "Retention period configured successfully");
    }

    /// <summary>
    /// Manually triggers hard-deletion of expired soft-deleted slots.
    /// </summary>
    [HttpPost("cleanup")]
    public async Task<IActionResult> Cleanup()
    {
        var result = await _mediator.Send(new HardDeleteExpiredSlotsCommand());
        return OkResponse(result, $"{result.DeletedCount} expired slot(s) permanently deleted");
    }
}

public class ConfigureRetentionRequest
{
    public int Days { get; set; }
}
