using ActionIn.Authentication.Application.Validation;
using ActionIn.Authentication.Domain.Errors;
using FluentValidation;

namespace ActionIn.Authentication.Application.Commands.Logout;

public sealed class LogoutCommandValidator : AbstractValidator<LogoutCommand>
{
    public LogoutCommandValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(c => c.RefreshToken)
            .NotEmpty().WithError(AuthenticationErrors.RefreshToken.Empty);
    }
}
