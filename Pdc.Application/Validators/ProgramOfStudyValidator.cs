using FluentValidation;
using Pdc.Application.DTOS;
using Pdc.Domain.Enums;

namespace Pdc.Application.Validators;

public class ProgramOfStudyValidator : AbstractValidator<ProgramOfStudyDTO>
{
    public ProgramOfStudyValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty()
            .Matches(@"^\d{3}\.?[A-Z0-9]\d\z");

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(255);

        RuleFor(x => x.ProgramType)
            .Must(s => Enum.IsDefined(typeof(ProgramType), s))
            .WithMessage("Invalid program type.");

        RuleFor(x => x.MonthsDuration)
            .GreaterThan(0);

        RuleFor(x => x.SpecificDurationHours)
            .GreaterThan(0);

        RuleFor(x => x.TotalDurationHours)
            .GreaterThan(0);

        RuleFor(x => x.PublishedOn)
            .NotEmpty();

        RuleFor(x => x.OptionalUnits)
            .NotEmpty();

        RuleFor(x => x.SpecificUnits)
            .NotEmpty();
    }
}
