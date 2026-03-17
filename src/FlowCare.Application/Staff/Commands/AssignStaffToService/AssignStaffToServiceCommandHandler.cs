using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using FlowCare.Application.Staff.Queries.ListStaff;
using FlowCare.Domain.Entities;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Staff.Commands.AssignStaffToService;

public class AssignStaffToServiceCommandHandler(
    IAppDbContext context,
    ICurrentUserService currentUser,
    IAuditService auditService
) : IRequestHandler<AssignStaffToServiceCommand, StaffDto>
{
    private readonly IAppDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;
    private readonly IAuditService _auditService = auditService;

    public async Task<StaffDto> Handle(AssignStaffToServiceCommand command, CancellationToken ct)
    {
        var staff = await _context
            .Users.Include(u => u.Branch)
            .Include(u => u.StaffServiceTypes)
                .ThenInclude(sst => sst.ServiceType)
            .FirstOrDefaultAsync(u => u.Id == command.StaffId && u.Role == RoleType.STAFF, ct);

        if (staff == null)
            throw new NotFoundException("Staff", command.StaffId);

        BranchAccessGuard.Enforce(_currentUser, staff.BranchId!);

        var serviceTypes = await _context
            .ServiceTypes.Where(s =>
                command.ServiceTypeIds.Contains(s.Id) && s.BranchId == staff.BranchId
            )
            .ToListAsync(ct);

        if (serviceTypes.Count != command.ServiceTypeIds.Count)
            throw new NotFoundException(
                "ServiceType",
                "one or more service types not found in this branch"
            );

        // Remove existing assignments
        var existing = await _context
            .StaffServiceTypes.Where(sst => sst.StaffId == command.StaffId)
            .ToListAsync(ct);

        foreach (var e in existing)
            _context.StaffServiceTypes.Remove(e);

        // Add new assignments
        foreach (var serviceTypeId in command.ServiceTypeIds)
        {
            _context.StaffServiceTypes.Add(
                new StaffServiceType { StaffId = command.StaffId, ServiceTypeId = serviceTypeId }
            );
        }

        await _context.SaveChangesAsync(ct);

        await _auditService.LogAsync(
            AuditActionType.STAFF_ASSIGNED,
            _currentUser.UserId!,
            _currentUser.Role!.ToString()!,
            "STAFF",
            command.StaffId,
            staff.BranchId,
            new { service_type_ids = command.ServiceTypeIds },
            ct
        );

        return new StaffDto
        {
            Id = staff.Id,
            Username = staff.Username,
            FullName = staff.FullName,
            Email = staff.Email,
            Role = staff.Role.ToString(),
            BranchId = staff.BranchId,
            BranchName = staff.Branch?.Name,
            IsActive = staff.IsActive,
            AssignedServices = serviceTypes.Select(s => s.Name).ToList(),
        };
    }
}
