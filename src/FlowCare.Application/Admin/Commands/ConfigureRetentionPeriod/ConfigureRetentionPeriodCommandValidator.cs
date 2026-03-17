using FluentValidation;

namespace FlowCare.Application.Admin.Commands.ConfigureRetentionPeriod;

public class ConfigureRetentionPeriodCommandValidator
    : AbstractValidator<ConfigureRetentionPeriodCommand>
{
    public ConfigureRetentionPeriodCommandValidator()
    {
        RuleFor(x => x.Days)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Retention period must be at least 1 day");
    }
}
