using Commons.I18n;
using Commons.Mediator;
using FluentValidation;
using Identity.Application.Resources;
using Identity.Application.Roles;

namespace Identity.Application.Users;

public sealed class CreateUserValidator : AbstractValidator<CreateUserDTO>
{
  public const int PasswordMinimumLength = 8;
  public const int PasswordMaximumLength = 128;

  public CreateUserValidator(IMediator mediator, ResxLocalizer localizer)
  {
    RuleFor(user => user.Email)
      .MustBeEmail(localizer)
      .MustAsync(async (user, email, cancellationToken) =>
        user.CompanyId is not > 0
        || !await mediator.QueryAsync(new EmailExistsQuery(email!, user.CompanyId.Value), cancellationToken)
          .ConfigureAwait(false))
      .WithMessage(_ => localizer[IdentityMessages.EmailAlreadyExists]);

    RuleFor(user => user.Password)
      .NotEmpty()
      .WithMessage(_ => localizer[IdentityMessages.PasswordRequired]);
    RuleFor(user => user.Password)
      .Length(PasswordMinimumLength, PasswordMaximumLength)
      .WithMessage(_ => localizer[IdentityMessages.PasswordLength])
      .Must(password => password!.Any(char.IsUpper))
      .WithMessage(_ => localizer[IdentityMessages.PasswordUppercase])
      .Must(password => password!.Any(char.IsLower))
      .WithMessage(_ => localizer[IdentityMessages.PasswordLowercase])
      .Must(password => password!.Any(char.IsDigit))
      .WithMessage(_ => localizer[IdentityMessages.PasswordDigit])
      .When(user => !string.IsNullOrEmpty(user.Password));

    RuleFor(user => user.CompanyId).MustBeCompanyId(localizer);

    RuleFor(user => user.RoleId)
      .Cascade(CascadeMode.Stop)
      .NotNull()
      .WithMessage(_ => localizer[IdentityMessages.RoleIdRequired])
      .MustAsync(async (roleId, cancellationToken) =>
        await mediator.QueryAsync(new RoleExistsQuery(roleId!.Value), cancellationToken).ConfigureAwait(false))
      .WithMessage(_ => localizer[IdentityMessages.RoleNotFound]);
  }
}
