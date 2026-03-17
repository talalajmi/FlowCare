using FluentValidation;

namespace FlowCare.Application.Slots.Commands.UpdateSlot;

public class UpdateSlotCommandValidator : AbstractValidator<UpdateSlotCommand>
{
    public UpdateSlotCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.Capacity)
            .GreaterThanOrEqualTo(1)
            .When(x => x.Capacity.HasValue)
            .WithMessage("Capacity must be at least 1");

        RuleFor(x => x.EndAt)
            .Must((cmd, endAt) => endAt > cmd.StartAt)
            .When(x => x.StartAt.HasValue && x.EndAt.HasValue)
            .WithMessage("EndAt must be after StartAt");
    }
}
