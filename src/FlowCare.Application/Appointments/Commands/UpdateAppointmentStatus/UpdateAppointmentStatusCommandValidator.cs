using FluentValidation;

namespace FlowCare.Application.Appointments.Commands.UpdateAppointmentStatus;

public class UpdateAppointmentStatusCommandValidator
    : AbstractValidator<UpdateAppointmentStatusCommand>
{
    private static readonly string[] AllowedStatuses = ["CHECKED_IN", "NO_SHOW", "COMPLETED"];

    public UpdateAppointmentStatusCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(s => AllowedStatuses.Contains(s))
            .WithMessage("Status must be one of: CHECKED_IN, NO_SHOW, COMPLETED");
    }
}
