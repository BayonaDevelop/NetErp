using Commons.I18n;
using Commons.Mediator;
using FluentValidation;
using Identity.Application.Dto.Requests;
using Identity.Application.Queries;
using Identity.Application.Resources;

namespace Identity.Application.Validators;

public sealed class CreateUserValidator : AbstractValidator<CreateUserDTO>
{
  public CreateUserValidator(IMediator mediator, ResxLocalizer localizer)
  {
    RuleFor(user => user.Email).MustBeNewEmail(mediator, localizer);

    RuleFor(user => user.Password).MustBeNewPassword(localizer);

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
