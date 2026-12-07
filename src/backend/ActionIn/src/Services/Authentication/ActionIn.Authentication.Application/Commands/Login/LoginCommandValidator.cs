using ActionIn.Authentication.Application.Validation;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Authentication.Domain.ValueObjects;
using FluentValidation;

namespace ActionIn.Authentication.Application.Commands.Login;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(c => c.Email)
            .NotEmpty().WithError(AuthenticationErrors.Email.Empty)
            .MaximumLength(Email.MaxLength).WithError(AuthenticationErrors.Email.TooLong);

        RuleFor(c => c.Password)
            .NotEmpty().WithError(AuthenticationErrors.Password.Empty)
            .MaximumLength(Password.MaxLength).WithError(AuthenticationErrors.Password.TooLong);
    }
}

