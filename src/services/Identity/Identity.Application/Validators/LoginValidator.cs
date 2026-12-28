using Commons.I18n;
using FluentValidation;
using Identity.Application.Dto.Requests;
using Identity.Application.Resources;

namespace Identity.Application.Validators;

public sealed class LoginValidator : AbstractValidator<LoginDTO>
{
  public LoginValidator(ResxLocalizer localizer)
  {
    RuleFor(credentials => credentials.Email).MustBeEmail(localizer);
    RuleFor(credentials => credentials.Password)
      .NotEmpty()
      .WithMessage(_ => localizer[IdentityMessages.PasswordRequired]);
  }
}
