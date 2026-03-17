using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Slots.Queries.ListAvailableSlots;

public class ListAvailableSlotsQueryHandler(IAppDbContext context)
    : IRequestHandler<ListAvailableSlotsQuery, PagedResult<SlotDto>>
{
    private readonly IAppDbContext _context = context;

    public async Task<PagedResult<SlotDto>> Handle(
        ListAvailableSlotsQuery request,
        CancellationToken ct
    )
    {
        var baseQuery =
            from s in _context.Slots
            where s.BranchId == request.BranchId && s.IsActive
            select s;

        if (!string.IsNullOrWhiteSpace(request.ServiceTypeId))
            baseQuery = baseQuery.Where(s => s.ServiceTypeId == request.ServiceTypeId);

        if (request.Date.HasValue)
        {
            var date = request.Date.Value;
            baseQuery = baseQuery.Where(s =>
                s.StartAt.Year == date.Year
                && s.StartAt.Month == date.Month
                && s.StartAt.Day == date.Day
            );
        }

        var projectedQuery =
            from s in baseQuery
            let isBooked = _context.Appointments.Any(a =>
                a.SlotId == s.Id && a.Status != AppointmentStatus.CANCELLED
            )
            select new SlotDto
            {
                Id = s.Id,
                BranchId = s.BranchId,
                ServiceTypeId = s.ServiceTypeId,
                ServiceTypeName = s.ServiceType.Name,
                StaffId = s.StaffId,
                StaffName = s.Staff != null ? s.Staff.FullName : null,
                StartAt = s.StartAt,
                EndAt = s.EndAt,
                Capacity = s.Capacity,
                IsAvailable = !isBooked,
            };

        var total = await projectedQuery.CountAsync(ct);

        var results = await projectedQuery
            .OrderBy(s => s.StartAt)
            .Skip((request.Page - 1) * request.Size)
            .Take(request.Size)
            .ToListAsync(ct);

        return new PagedResult<SlotDto>
        {
            Results = results,
            Total = total,
            Page = request.Page,
            Size = request.Size,
        };
    }
}
