using FluentValidation;

namespace FlowCare.Application.Slots.Commands.CreateSlot;

public class CreateSlotCommandValidator : AbstractValidator<CreateSlotCommand>
{
    public CreateSlotCommandValidator()
    {
        RuleFor(x => x.Slots).NotEmpty().WithMessage("At least one slot is required");

        RuleForEach(x => x.Slots)
            .ChildRules(slot =>
            {
                slot.RuleFor(s => s.BranchId).NotEmpty();
                slot.RuleFor(s => s.ServiceTypeId).NotEmpty();
                slot.RuleFor(s => s.Capacity).GreaterThanOrEqualTo(1);
                slot.RuleFor(s => s.StartAt)
                    .Must((s, startAt) => startAt < s.EndAt)
                    .WithMessage("StartAt must be before EndAt");
            });
    }
}
