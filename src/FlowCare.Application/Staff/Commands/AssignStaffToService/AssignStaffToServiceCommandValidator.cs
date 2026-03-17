using FluentValidation;

namespace FlowCare.Application.Staff.Commands.AssignStaffToService;

public class AssignStaffToServiceCommandValidator : AbstractValidator<AssignStaffToServiceCommand>
{
    public AssignStaffToServiceCommandValidator()
    {
        RuleFor(x => x.StaffId).NotEmpty();
        RuleFor(x => x.ServiceTypeIds).NotNull();
    }
}
