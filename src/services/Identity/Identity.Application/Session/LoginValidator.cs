using Commons.I18n;
using FluentValidation;
using Identity.Application.Resources;
using Identity.Application.Users;

namespace Identity.Application.Session;

public sealed class LoginValidator : AbstractValidator<LoginDTO>
{
  public LoginValidator(ResxLocalizer localizer)
  {
    RuleFor(credentials => credentials.Email).MustBeEmail(localizer);
    RuleFor(credentials => credentials.Password)
      .NotEmpty()
      .WithMessage(_ => localizer[IdentityMessages.PasswordRequired]);
    RuleFor(credentials => credentials.CompanyId).MustBeCompanyId(localizer);
  }
}
