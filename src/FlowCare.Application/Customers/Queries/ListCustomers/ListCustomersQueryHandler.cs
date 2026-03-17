using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Customers.Queries.ListCustomers;

public class ListCustomersQueryHandler(IAppDbContext context)
    : IRequestHandler<ListCustomersQuery, PagedResult<CustomerDto>>
{
    private readonly IAppDbContext _context = context;

    public async Task<PagedResult<CustomerDto>> Handle(
        ListCustomersQuery request,
        CancellationToken ct
    )
    {
        var query = _context.Users.Where(u => u.Role == RoleType.CUSTOMER);

        if (!string.IsNullOrWhiteSpace(request.Term))
        {
            var term = request.Term.ToLower();
            query = query.Where(u =>
                u.FullName.ToLower().Contains(term)
                || u.Email.ToLower().Contains(term)
                || u.Username.ToLower().Contains(term)
                || (u.Phone != null && u.Phone.Contains(term))
            );
        }

        var total = await query.CountAsync(ct);

        var results = await query
            .OrderBy(u => u.FullName)
            .Skip((request.Page - 1) * request.Size)
            .Take(request.Size)
            .Select(u => new CustomerDto
            {
                Id = u.Id,
                Username = u.Username,
                FullName = u.FullName,
                Email = u.Email,
                Phone = u.Phone,
                IsActive = u.IsActive,
                HasIdImage = u.IdImagePath != null,
                CreatedAt = u.CreatedAt,
            })
            .ToListAsync(ct);

        return new PagedResult<CustomerDto>
        {
            Results = results,
            Total = total,
            Page = request.Page,
            Size = request.Size,
        };
    }
}
