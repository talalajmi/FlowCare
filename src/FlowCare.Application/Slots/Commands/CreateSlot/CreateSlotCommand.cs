using FlowCare.Application.Slots.Queries.ListAvailableSlots;
using MediatR;

namespace FlowCare.Application.Slots.Commands.CreateSlot;

public class CreateSlotCommand : IRequest<List<SlotDto>>
{
    public List<SlotInput> Slots { get; set; } = [];
}

public class SlotInput
{
    public string BranchId { get; set; } = string.Empty;
    public string ServiceTypeId { get; set; } = string.Empty;
    public string? StaffId { get; set; }
    public DateTimeOffset StartAt { get; set; }
    public DateTimeOffset EndAt { get; set; }
    public int Capacity { get; set; } = 1;
}
