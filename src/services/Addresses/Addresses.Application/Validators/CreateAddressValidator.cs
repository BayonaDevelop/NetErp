using Addresses.Application.Dto.Requests;
using Addresses.Application.Resources;
using Commons.I18n;
using FluentValidation;

namespace Addresses.Application.Validators;

public sealed class CreateAddressValidator : AbstractValidator<CreateAddressDTO>
{
  public CreateAddressValidator(IValidator<AddressStreetDTO> streetValidator, ResxLocalizer localizer)
  {
    RuleFor(address => address.ZipCode)
      .MaximumLength(CreateAddressDTO.ZipCodeMaximumLength)
      .WithMessage(_ => localizer[AddressesMessages.ZipCodeTooLong]);
    RuleFor(address => address.InternalNumber)
      .MaximumLength(CreateAddressDTO.NumberMaximumLength)
      .WithMessage(_ => localizer[AddressesMessages.InternalNumberTooLong]);
    RuleFor(address => address.ExternalNumber)
      .MaximumLength(CreateAddressDTO.NumberMaximumLength)
      .WithMessage(_ => localizer[AddressesMessages.ExternalNumberTooLong]);
    RuleFor(address => address.Street)
      .NotNull()
      .WithMessage(_ => localizer[AddressesMessages.StreetRequired])
      .SetValidator(streetValidator!);
    RuleFor(address => address.StreetA).SetValidator(streetValidator!);
    RuleFor(address => address.StreetB).SetValidator(streetValidator!);
  }
}
