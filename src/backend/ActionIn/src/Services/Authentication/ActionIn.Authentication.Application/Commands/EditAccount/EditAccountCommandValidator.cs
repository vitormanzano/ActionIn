using ActionIn.Authentication.Application.Validation;
using ActionIn.Authentication.Domain.Errors;
using FluentValidation;

namespace ActionIn.Authentication.Application.Commands.EditAccount;

public sealed class EditAccountCommandValidator : AbstractValidator<EditAccountCommand>
{
    public EditAccountCommandValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(c => c.CurrentPassword)
            .NotEmpty().WithError(AuthenticationErrors.Password.Empty)
            .When(c => c.NewPassword is not null);

        RuleFor(c => c)
            .Must(c => c.Username is not null || c.NewPassword is not null)
            .WithError(AuthenticationErrors.Account.EmptyUsernameOrPassword)
            .OverridePropertyName("Account");

    }
}
