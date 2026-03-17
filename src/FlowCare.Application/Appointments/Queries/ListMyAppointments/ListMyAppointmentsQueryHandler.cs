using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Appointments.Queries.ListMyAppointments;

public class ListMyAppointmentsQueryHandler(IAppDbContext context, ICurrentUserService currentUser)
    : IRequestHandler<ListMyAppointmentsQuery, PagedResult<AppointmentDto>>
{
    private readonly IAppDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;

    public async Task<PagedResult<AppointmentDto>> Handle(
        ListMyAppointmentsQuery request,
        CancellationToken ct
    )
    {
        var query = _context
            .Appointments.Include(a => a.Slot)
            .Include(a => a.Branch)
            .Include(a => a.ServiceType)
            .Include(a => a.Staff)
            .Include(a => a.Customer)
            .Where(a => a.CustomerId == _currentUser.UserId);

        if (!string.IsNullOrWhiteSpace(request.Term))
        {
            var term = request.Term.ToLower();
            query = query.Where(a =>
                a.Branch.Name.ToLower().Contains(term)
                || a.ServiceType.Name.ToLower().Contains(term)
                || a.Status.ToString().ToLower().Contains(term)
            );
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((request.Page - 1) * request.Size)
            .Take(request.Size)
            .ToListAsync(ct);

        var results = items
            .Select(a => new AppointmentDto
            {
                Id = a.Id,
                SlotId = a.SlotId,
                CustomerId = a.CustomerId,
                CustomerName = a.Customer.FullName,
                BranchId = a.BranchId,
                BranchName = a.Branch.Name,
                ServiceTypeId = a.ServiceTypeId,
                ServiceTypeName = a.ServiceType.Name,
                StaffId = a.StaffId,
                StaffName = a.Staff?.FullName,
                Status = a.Status.ToString(),
                Notes = a.Notes,
                HasAttachment = a.AttachmentPath != null,
                QueueNumber = a.QueueNumber,
                StartAt = a.Slot?.StartAt ?? default,
                EndAt = a.Slot?.EndAt ?? default,
                CreatedAt = a.CreatedAt,
            })
            .ToList();

        return new PagedResult<AppointmentDto>
        {
            Results = results,
            Total = total,
            Page = request.Page,
            Size = request.Size,
        };
    }
}
