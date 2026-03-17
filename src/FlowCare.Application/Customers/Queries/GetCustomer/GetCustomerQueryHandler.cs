using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Customers.Queries.ListCustomers;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Customers.Queries.GetCustomer;

public class GetCustomerQueryHandler(IAppDbContext context)
    : IRequestHandler<GetCustomerQuery, CustomerDetailDto>
{
    private readonly IAppDbContext _context = context;

    public async Task<CustomerDetailDto> Handle(GetCustomerQuery request, CancellationToken ct)
    {
        var customer = await _context.Users.FirstOrDefaultAsync(
            u => u.Id == request.Id && u.Role == RoleType.CUSTOMER,
            ct
        );

        if (customer == null)
            throw new NotFoundException("Customer", request.Id);

        return new CustomerDetailDto
        {
            Id = customer.Id,
            Username = customer.Username,
            FullName = customer.FullName,
            Email = customer.Email,
            Phone = customer.Phone,
            IsActive = customer.IsActive,
            HasIdImage = customer.IdImagePath != null,
            CreatedAt = customer.CreatedAt,
            IdImageUrl =
                customer.IdImagePath != null ? $"/api/customers/{customer.Id}/id-image" : null,
        };
    }
}
