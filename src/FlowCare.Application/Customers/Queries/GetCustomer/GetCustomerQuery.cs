using FlowCare.Application.Customers.Queries.ListCustomers;
using MediatR;

namespace FlowCare.Application.Customers.Queries.GetCustomer;

public record GetCustomerQuery : IRequest<CustomerDetailDto>
{
    public string Id { get; init; } = string.Empty;
}

public class CustomerDetailDto : CustomerDto
{
    public string? IdImageUrl { get; set; }
}
