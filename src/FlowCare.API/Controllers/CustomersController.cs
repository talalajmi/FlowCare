using FlowCare.API.Filters;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Customers.Queries.GetCustomer;
using FlowCare.Application.Customers.Queries.ListCustomers;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.API.Controllers;

[Route("api/v1/customers")]
[AuthorizeRole(RoleType.BRANCH_MANAGER, RoleType.ADMIN)]
public class CustomersController(
    IMediator mediator,
    IAppDbContext context,
    IFileStorageService fileService
) : BaseController
{
    private readonly IMediator _mediator = mediator;
    private readonly IAppDbContext _context = context;
    private readonly IFileStorageService _fileService = fileService;

    /// <summary>
    /// Lists all registered customers with pagination and search.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        [FromQuery] string? term = null
    )
    {
        var result = await _mediator.Send(
            new ListCustomersQuery
            {
                Page = page,
                Size = size,
                Term = term,
            }
        );
        return PagedResponse(result.Results, result.Total, result.Page, result.Size);
    }

    /// <summary>
    /// Gets detailed information about a specific customer.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id)
    {
        var result = await _mediator.Send(new GetCustomerQuery { Id = id });
        return OkResponse(result);
    }

    /// <summary>
    /// Downloads the customer's ID image (admin only).
    /// </summary>
    [HttpGet("{id}/id-image")]
    [AuthorizeRole(RoleType.ADMIN)]
    public async Task<IActionResult> DownloadIdImage(string id)
    {
        var customer = await _context.Users.FirstOrDefaultAsync(u =>
            u.Id == id && u.Role == RoleType.CUSTOMER
        );

        if (customer == null)
            return NotFoundResponse("Customer not found");

        if (string.IsNullOrEmpty(customer.IdImagePath))
            return NotFoundResponse("This customer has no ID image");

        var result = await _fileService.DownloadAsync(
            StorageBuckets.CustomerIds,
            customer.IdImagePath,
            HttpContext.RequestAborted
        );
        return File(result.Stream, result.ContentType);
    }
}
