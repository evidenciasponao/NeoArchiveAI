using FluentValidation;

namespace NeoArchiveAI.Application.Users.Commands.PromoteUserToAdmin;

public sealed class PromoteUserToAdminValidator
    : AbstractValidator<PromoteUserToAdminCommand>
{
    public PromoteUserToAdminValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(200);
    }
}
