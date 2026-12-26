using ActionIn.Authentication.Application.Validation;
using ActionIn.Authentication.Domain.Errors;
using FluentValidation;

namespace ActionIn.Authentication.Application.Commands.Refresh;

public sealed class RefreshCommandValidator : AbstractValidator<RefreshCommand>
{
    public RefreshCommandValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(c => c.RefreshToken)
            .NotEmpty().WithError(AuthenticationErrors.RefreshToken.Empty);
    }
}


