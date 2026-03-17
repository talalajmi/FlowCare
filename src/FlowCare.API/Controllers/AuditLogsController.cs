using FlowCare.API.Filters;
using FlowCare.Application.Admin.Queries.ExportAuditLogsCsv;
using FlowCare.Application.Admin.Queries.ListAuditLogs;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace FlowCare.API.Controllers;

[Route("api/v1/audit-logs")]
[AuthorizeRole(RoleType.BRANCH_MANAGER, RoleType.ADMIN)]
public class AuditLogsController(IMediator mediator) : BaseController
{
    private readonly IMediator _mediator = mediator;

    /// <summary>
    /// Lists audit logs with pagination and search (managers see own branch only).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        [FromQuery] string? term = null
    )
    {
        var result = await _mediator.Send(
            new ListAuditLogsQuery
            {
                Page = page,
                Size = size,
                Term = term,
            }
        );
        return PagedResponse(result.Results, result.Total, result.Page, result.Size);
    }

    /// <summary>
    /// Exports all audit logs as a CSV file (admin only).
    /// </summary>
    [HttpGet("export")]
    [AuthorizeRole(RoleType.ADMIN)]
    public async Task<IActionResult> Export()
    {
        var csvBytes = await _mediator.Send(new ExportAuditLogsCsvQuery());
        return File(
            csvBytes,
            "text/csv",
            $"audit-logs-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.csv"
        );
    }
}
