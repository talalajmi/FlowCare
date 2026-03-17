using MediatR;

namespace FlowCare.Application.Slots.Commands.SoftDeleteSlot;

public record SoftDeleteSlotCommand : IRequest<Unit>
{
    public string Id { get; init; } = string.Empty;
}
