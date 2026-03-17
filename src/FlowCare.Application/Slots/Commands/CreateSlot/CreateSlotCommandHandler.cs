using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using FlowCare.Application.Slots.Queries.ListAvailableSlots;
using FlowCare.Domain.Entities;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Slots.Commands.CreateSlot;

public class CreateSlotCommandHandler(
    IAppDbContext context,
    ICurrentUserService currentUser,
    IAuditService auditService
) : IRequestHandler<CreateSlotCommand, List<SlotDto>>
{
    private readonly IAppDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;
    private readonly IAuditService _auditService = auditService;

    public async Task<List<SlotDto>> Handle(CreateSlotCommand command, CancellationToken ct)
    {
        var createdSlots = new List<Slot>();

        foreach (var input in command.Slots)
        {
            var branch = await _context.Branches.FirstOrDefaultAsync(
                b => b.Id == input.BranchId,
                ct
            );
            if (branch == null)
                throw new NotFoundException("Branch", input.BranchId);

            BranchAccessGuard.Enforce(_currentUser, input.BranchId);

            var serviceType = await _context.ServiceTypes.FirstOrDefaultAsync(
                s => s.Id == input.ServiceTypeId && s.BranchId == input.BranchId,
                ct
            );
            if (serviceType == null)
                throw new NotFoundException("ServiceType", input.ServiceTypeId);

            if (input.StaffId != null)
            {
                var staff = await _context.Users.FirstOrDefaultAsync(
                    u =>
                        u.Id == input.StaffId
                        && u.BranchId == input.BranchId
                        && u.Role == RoleType.STAFF,
                    ct
                );
                if (staff == null)
                    throw new NotFoundException("Staff", input.StaffId);

                // Check for overlapping slots for the same staff member
                var hasOverlap = await _context
                    .Slots.Where(s =>
                        s.StaffId == input.StaffId
                        && s.BranchId == input.BranchId
                        && s.StartAt < input.EndAt
                        && s.EndAt > input.StartAt
                    )
                    .AnyAsync(ct);

                if (hasOverlap)
                {
                    throw new ConflictException(
                        $"Staff '{input.StaffId}' already has a slot that overlaps with {input.StartAt:HH:mm} - {input.EndAt:HH:mm}"
                    );
                }
            }

            var slot = new Slot
            {
                Id = IdGenerator.NewSlotId(),
                BranchId = input.BranchId,
                ServiceTypeId = input.ServiceTypeId,
                StaffId = input.StaffId,
                StartAt = input.StartAt,
                EndAt = input.EndAt,
                Capacity = input.Capacity,
                IsActive = true,
            };

            _context.Slots.Add(slot);
            createdSlots.Add(slot);
        }

        await _context.SaveChangesAsync(ct);

        foreach (var slot in createdSlots)
        {
            await _auditService.LogAsync(
                AuditActionType.SLOT_CREATED,
                _currentUser.UserId!,
                _currentUser.Role!.ToString()!,
                "SLOT",
                slot.Id,
                slot.BranchId,
                new
                {
                    branch_id = slot.BranchId,
                    service_type_id = slot.ServiceTypeId,
                    staff_id = slot.StaffId,
                },
                ct
            );
        }

        var serviceTypeIds = createdSlots.Select(s => s.ServiceTypeId).Distinct().ToList();
        var staffIds = createdSlots
            .Select(s => s.StaffId)
            .Where(s => s != null)
            .Distinct()
            .ToList();

        var serviceTypes = await _context
            .ServiceTypes.Where(s => serviceTypeIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.Name, ct);

        var staffUsers = await _context
            .Users.Where(u => staffIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName, ct);

        return createdSlots
            .Select(s => new SlotDto
            {
                Id = s.Id,
                BranchId = s.BranchId,
                ServiceTypeId = s.ServiceTypeId,
                ServiceTypeName = serviceTypes.GetValueOrDefault(s.ServiceTypeId),
                StaffId = s.StaffId,
                StaffName = s.StaffId != null ? staffUsers.GetValueOrDefault(s.StaffId) : null,
                StartAt = s.StartAt,
                EndAt = s.EndAt,
                Capacity = s.Capacity,
                IsAvailable = true,
            })
            .ToList();
    }
}
