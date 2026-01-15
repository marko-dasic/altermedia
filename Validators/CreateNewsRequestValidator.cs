using FluentValidation;
using NewsAgency.Api.Dtos;

namespace NewsAgency.Api.Validators;

public class CreateNewsDtoValidator : AbstractValidator<CreateNewsDto>
{
    public CreateNewsDtoValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Body)
            .NotEmpty()
            .MaximumLength(1000);
    }
}

