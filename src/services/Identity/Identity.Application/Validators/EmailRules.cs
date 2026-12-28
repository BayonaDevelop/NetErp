using Commons.I18n;
using Commons.Mediator;
using FluentValidation;
using Identity.Application.Queries;
using Identity.Application.Resources;

namespace Identity.Application.Validators;

public static class EmailRules
{
  public const int MaximumLength = 256;

  public static IRuleBuilderOptions<T, string?> MustBeEmail<T>(
    this IRuleBuilderInitial<T, string?> rule, ResxLocalizer localizer) =>
    rule
      .Cascade(CascadeMode.Stop)
      .NotEmpty()
      .WithMessage(_ => localizer[IdentityMessages.EmailRequired])
      .MaximumLength(MaximumLength)
      .WithMessage(_ => localizer[IdentityMessages.EmailTooLong])
      .EmailAddress()
      .WithMessage(_ => localizer[IdentityMessages.EmailInvalid]);

  public static IRuleBuilderOptions<T, string?> MustBeNewEmail<T>(
    this IRuleBuilderInitial<T, string?> rule, IMediator mediator, ResxLocalizer localizer) =>
    rule
      .MustBeEmail(localizer)
      .MustAsync(async (email, cancellationToken) =>
        !await mediator.QueryAsync(new EmailExistsQuery(email!), cancellationToken).ConfigureAwait(false))
      .WithMessage(_ => localizer[IdentityMessages.EmailAlreadyExists]);

  public static IRuleBuilderOptions<T, long?> MustBeCompanyId<T>(
    this IRuleBuilderInitial<T, long?> rule, ResxLocalizer localizer) =>
    rule
      .Cascade(CascadeMode.Stop)
      .NotNull()
      .WithMessage(_ => localizer[IdentityMessages.CompanyIdRequired])
      .GreaterThan(0)
      .WithMessage(_ => localizer[IdentityMessages.CompanyIdNotPositive]);
}
