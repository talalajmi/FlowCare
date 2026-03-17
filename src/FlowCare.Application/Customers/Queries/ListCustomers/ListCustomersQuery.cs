using FlowCare.Application.Common.Models;
using MediatR;

namespace FlowCare.Application.Customers.Queries.ListCustomers;

public record ListCustomersQuery : IRequest<PagedResult<CustomerDto>>
{
    public int Page { get; init; } = 1;
    public int Size { get; init; } = 20;
    public string? Term { get; init; }
}

public class CustomerDto
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public bool IsActive { get; set; }
    public bool HasIdImage { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
