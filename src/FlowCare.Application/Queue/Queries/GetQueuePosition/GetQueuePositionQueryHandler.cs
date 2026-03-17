using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Queue.Queries.GetQueuePosition;

public class GetQueuePositionQueryHandler(IAppDbContext context) : IRequestHandler<GetQueuePositionQuery, QueuePositionDto>
{
    private readonly IAppDbContext _context = context;

    public async Task<QueuePositionDto> Handle(GetQueuePositionQuery query, CancellationToken ct)
    {
        var branch = await _context.Branches
            .FirstOrDefaultAsync(b => b.Id == query.BranchId, ct);

        if (branch == null)
            throw new NotFoundException("Branch", query.BranchId);

        var todayStart = DateTimeOffset.UtcNow.Date;
        var todayEnd = todayStart.AddDays(1);

        var todaysAppointments = await _context.Appointments
            .Where(a => a.BranchId == query.BranchId && a.CreatedAt >= todayStart && a.CreatedAt < todayEnd)
            .ToListAsync(ct);

        var totalBooked = todaysAppointments.Count(a => a.Status == AppointmentStatus.BOOKED);
        var totalCheckedIn = todaysAppointments.Count(a => a.Status == AppointmentStatus.CHECKED_IN);
        var totalCompleted = todaysAppointments.Count(a => a.Status == AppointmentStatus.COMPLETED);
        var totalNoShow = todaysAppointments.Count(a => a.Status == AppointmentStatus.NO_SHOW);
        var totalWaiting = totalBooked + totalCheckedIn;

        var currentServing = todaysAppointments
            .Where(a => a.Status == AppointmentStatus.CHECKED_IN)
            .Select(a => a.QueueNumber ?? 0)
            .DefaultIfEmpty(0)
            .Max();

        var nextInLineRaw = todaysAppointments
            .Where(a => a.Status == AppointmentStatus.BOOKED)
            .Select(a => a.QueueNumber ?? 0)
            .DefaultIfEmpty(0)
            .Min();

        var nextInLine = nextInLineRaw == 0 ? 0 : nextInLineRaw;

        return new QueuePositionDto
        {
            BranchId = branch.Id,
            BranchName = branch.Name,
            Date = DateOnly.FromDateTime(todayStart),
            CurrentServing = currentServing,
            NextInLine = nextInLine,
            TotalWaiting = totalWaiting,
            TotalCheckedIn = totalCheckedIn,
            TotalCompleted = totalCompleted,
            TotalNoShow = totalNoShow,
            TotalBooked = totalBooked,
        };
    }
}
