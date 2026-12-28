using System.Globalization;
using System.Numerics;
using Addresses.Application.Resources;
using Commons.I18n;
using FluentValidation;

namespace Addresses.Application.Catalogs;

internal static class ParentIdentifier
{
  public static IRuleBuilderOptions<T, string?> MustBeIdentifier<T, TNumber>(
    this IRuleBuilderInitial<T, string?> rule, ResxLocalizer localizer, string requiredMessageKey)
    where TNumber : struct, IBinaryInteger<TNumber> =>
    rule
      .Cascade(CascadeMode.Stop)
      .NotEmpty()
      .WithMessage(_ => localizer[requiredMessageKey])
      .Must(IsInteger<BigInteger>)
      .WithMessage(_ => localizer[AddressesMessages.IdentifierNotNumeric])
      .Must(IsInteger<TNumber>)
      .WithMessage(_ => localizer[AddressesMessages.IdentifierOutOfRange]);

  public static TNumber Parse<TNumber>(string? validatedText) where TNumber : struct, IBinaryInteger<TNumber> =>
    TNumber.Parse(validatedText!, NumberStyles.Integer, CultureInfo.InvariantCulture);

  private static bool IsInteger<TNumber>(string? text) where TNumber : struct, IBinaryInteger<TNumber> =>
    TNumber.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
}
