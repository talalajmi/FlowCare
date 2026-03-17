using MediatR;

namespace FlowCare.Application.Admin.Commands.HardDeleteExpiredSlots;

public class HardDeleteExpiredSlotsCommand : IRequest<HardDeleteResult> { }

public class HardDeleteResult
{
    public int DeletedCount { get; set; }
    public List<string> DeletedSlotIds { get; set; } = [];
}
