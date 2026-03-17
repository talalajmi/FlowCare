using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Slots.Commands.SoftDeleteSlot;

public class SoftDeleteSlotCommandHandler(
    IAppDbContext context,
    ICurrentUserService currentUser,
    IAuditService auditService
) : IRequestHandler<SoftDeleteSlotCommand, Unit>
{
    private readonly IAppDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;
    private readonly IAuditService _auditService = auditService;

    public async Task<Unit> Handle(SoftDeleteSlotCommand command, CancellationToken ct)
    {
        var slot = await _context
            .Slots.IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.Id == command.Id, ct);

        if (slot == null)
            throw new NotFoundException("Slot", command.Id);

        if (slot.DeletedAt != null)
            throw new ConflictException("Slot is already deleted");

        BranchAccessGuard.Enforce(_currentUser, slot.BranchId);

        slot.DeletedAt = DateTimeOffset.UtcNow;
        await _context.SaveChangesAsync(ct);

        await _auditService.LogAsync(
            AuditActionType.SLOT_SOFT_DELETED,
            _currentUser.UserId!,
            _currentUser.Role!.ToString()!,
            "SLOT",
            slot.Id,
            slot.BranchId,
            null,
            ct
        );

        return Unit.Value;
    }
}
