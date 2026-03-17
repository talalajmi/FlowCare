using FlowCare.Application.Common.Interfaces;
using MediatR;

namespace FlowCare.Application.Admin.Commands.HardDeleteExpiredSlots;

public class HardDeleteExpiredSlotsCommandHandler(
    ISlotCleanupService cleanupService,
    ICurrentUserService currentUser
) : IRequestHandler<HardDeleteExpiredSlotsCommand, HardDeleteResult>
{
    private readonly ISlotCleanupService _cleanupService = cleanupService;
    private readonly ICurrentUserService _currentUser = currentUser;

    public async Task<HardDeleteResult> Handle(
        HardDeleteExpiredSlotsCommand command,
        CancellationToken ct
    )
    {
        var result = await _cleanupService.CleanupExpiredSlotsAsync(
            _currentUser.UserId!,
            _currentUser.Role!.ToString()!,
            ct
        );

        return new HardDeleteResult
        {
            DeletedCount = result.DeletedCount,
            DeletedSlotIds = result.DeletedSlotIds,
        };
    }
}
