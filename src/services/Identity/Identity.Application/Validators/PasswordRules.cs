using Commons.I18n;
using FluentValidation;
using Identity.Application.Resources;

namespace Identity.Application.Validators;

public static class PasswordRules
{
  public const int MinimumLength = 8;
  public const int MaximumLength = 128;

  /// <summary>
  /// Una contraseña vacía solo informa que falta; las demás informan todo lo que incumplen.
  /// </summary>
  public static void MustBeNewPassword<T>(
    this IRuleBuilderInitial<T, string?> rule, ResxLocalizer localizer) =>
    rule
      .NotEmpty()
      .WithMessage(_ => localizer[IdentityMessages.PasswordRequired])
      .Must(password => IsEmptyOr(password, text => text.Length is >= MinimumLength and <= MaximumLength))
      .WithMessage(_ => localizer[IdentityMessages.PasswordLength])
      .Must(password => IsEmptyOr(password, text => text.Any(char.IsUpper)))
      .WithMessage(_ => localizer[IdentityMessages.PasswordUppercase])
      .Must(password => IsEmptyOr(password, text => text.Any(char.IsLower)))
      .WithMessage(_ => localizer[IdentityMessages.PasswordLowercase])
      .Must(password => IsEmptyOr(password, text => text.Any(char.IsDigit)))
      .WithMessage(_ => localizer[IdentityMessages.PasswordDigit]);

  private static bool IsEmptyOr(string? password, Func<string, bool> isValid) =>
    string.IsNullOrEmpty(password) || isValid(password);
}
