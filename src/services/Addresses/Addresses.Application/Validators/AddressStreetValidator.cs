using Addresses.Application.Dto.Requests;
using Addresses.Application.Queries;
using Addresses.Application.Resources;
using Commons.I18n;
using Commons.Mediator;
using FluentValidation;

namespace Addresses.Application.Validators;

public sealed class AddressStreetValidator : AbstractValidator<AddressStreetDTO>
{
  public AddressStreetValidator(IMediator mediator, ResxLocalizer localizer)
  {
    RuleFor(street => street.Name)
      .NotEmpty()
      .WithMessage(_ => localizer[AddressesMessages.StreetNameRequired]);
    RuleFor(street => street.SettlementName)
      .NotEmpty()
      .WithMessage(_ => localizer[AddressesMessages.SettlementNameRequired]);
    RuleFor(street => street.SettlementTypeId)
      .Cascade(CascadeMode.Stop)
      .NotNull()
      .WithMessage(_ => localizer[AddressesMessages.SettlementTypeIdRequired])
      .MustAsync(async (id, cancellationToken) =>
        await mediator.QueryAsync(new SettlementTypeExistsQuery(id!.Value), cancellationToken).ConfigureAwait(false))
      .WithMessage(_ => localizer[AddressesMessages.SettlementTypeNotFound]);
    RuleFor(street => street.LocalityId)
      .Cascade(CascadeMode.Stop)
      .NotNull()
      .WithMessage(_ => localizer[AddressesMessages.LocalityIdRequired])
      .MustAsync(async (id, cancellationToken) =>
        await mediator.QueryAsync(new LocalityExistsQuery(id!.Value), cancellationToken).ConfigureAwait(false))
      .WithMessage(_ => localizer[AddressesMessages.LocalityNotFound]);
  }
}
