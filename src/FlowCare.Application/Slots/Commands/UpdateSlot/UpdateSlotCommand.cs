using FlowCare.Application.Slots.Queries.ListAvailableSlots;
using MediatR;

namespace FlowCare.Application.Slots.Commands.UpdateSlot;

public class UpdateSlotCommand : IRequest<SlotDto>
{
    public string Id { get; set; } = string.Empty;
    public string? StaffId { get; set; }
    public DateTimeOffset? StartAt { get; set; }
    public DateTimeOffset? EndAt { get; set; }
    public int? Capacity { get; set; }
    public bool? IsActive { get; set; }
}
