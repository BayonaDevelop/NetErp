using Commons.I18n;
using Commons.Mediator;
using FluentValidation;
using Identity.Application.Dto.Requests;

namespace Identity.Application.Validators;

public sealed class UserCredentialsValidator : AbstractValidator<UserCredentialsDTO>
{
  public UserCredentialsValidator(IMediator mediator, ResxLocalizer localizer)
  {
    RuleFor(user => user.Email).MustBeNewEmail(mediator, localizer);
    RuleFor(user => user.Password).MustBeNewPassword(localizer);
  }
}
