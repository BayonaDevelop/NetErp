using System.Text.RegularExpressions;
using Commons.I18n;
using Commons.Mediator;
using Company.Application.Commands;
using Company.Application.Dto.Requests;
using Company.Application.Queries;
using Company.Application.Resources;
using FluentValidation;

namespace Company.Application.Validators;

public sealed partial class RegisterCompanyValidator : AbstractValidator<RegisterCompanyDTO>
{
  private readonly IMediator _mediator;
  private readonly ResxLocalizer _localizer;

  public RegisterCompanyValidator(IMediator mediator, ResxLocalizer localizer)
  {
    _mediator = mediator;
    _localizer = localizer;

    RuleFor(company => company.Rfc)
      .Cascade(CascadeMode.Stop)
      .NotEmpty()
      .WithMessage(_ => localizer[CompanyMessages.RfcRequired])
      .Must(rfc => RfcFormat().IsMatch(rfc!))
      .WithMessage(_ => localizer[CompanyMessages.RfcInvalid])
      .MustAsync(async (rfc, cancellationToken) =>
        !await mediator.QueryAsync(new CompanyExistsQuery(rfc!), cancellationToken).ConfigureAwait(false))
      .WithMessage(_ => localizer[CompanyMessages.CompanyAlreadyExists]);
    RuleFor(company => company.Curp)
      .Cascade(CascadeMode.Stop)
      .Must((company, _) => !IsLegalEntity(company))
      .WithMessage(_ => localizer[CompanyMessages.CurpOnlyForIndividuals])
      .Must(curp => CurpFormat().IsMatch(curp!))
      .WithMessage(_ => localizer[CompanyMessages.CurpInvalid])
      .When(company => company.Curp is not null);
    RuleFor(company => company.LegalName)
      .NotEmpty()
      .WithMessage(_ => localizer[CompanyMessages.LegalNameRequired]);
    RuleFor(company => company.TaxRegime)
      .Cascade(CascadeMode.Stop)
      .NotEmpty()
      .WithMessage(_ => localizer[CompanyMessages.TaxRegimeRequired])
      .Must(code => TaxRegimeFormat().IsMatch(code!))
      .WithMessage(_ => localizer[CompanyMessages.TaxRegimeInvalid])
      .CustomAsync(ValidateTaxRegimeAsync);
    RuleFor(company => company.Address)
      .NotNull()
      .WithMessage(_ => localizer[CompanyMessages.AddressRequired]);
    RuleFor(company => company.User)
      .Cascade(CascadeMode.Stop)
      .NotNull()
      .WithMessage(_ => localizer[CompanyMessages.UserRequired])
      .CustomAsync(ValidateUserAsync);
  }

  private async Task ValidateTaxRegimeAsync(
    string? code, ValidationContext<RegisterCompanyDTO> context, CancellationToken cancellationToken)
  {
    var regime = await _mediator.QueryAsync(new GetTaxRegimeQuery(code!), cancellationToken).ConfigureAwait(false);
    if (regime is null)
    {
      context.AddFailure(_localizer[CompanyMessages.TaxRegimeNotFound]);
      return;
    }

    var company = context.InstanceToValidate;
    if ((IsLegalEntity(company) && !regime.AppliesToLegalEntities)
      || (IsIndividual(company) && !regime.AppliesToIndividuals))
    {
      context.AddFailure(_localizer[CompanyMessages.TaxRegimeNotAllowed]);
    }
  }

  private async Task ValidateUserAsync(
    CompanyUserDTO? user, ValidationContext<RegisterCompanyDTO> context, CancellationToken cancellationToken)
  {
    var errors = await _mediator
      .SendAsync(new ValidateAdministratorCommand(user!), cancellationToken)
      .ConfigureAwait(false);
    foreach (var error in errors)
    {
      context.AddFailure(error.Field, error.Message);
    }
  }

  private static bool IsLegalEntity(RegisterCompanyDTO company) =>
    HasValidRfc(company, RegisterCompanyDTO.LegalEntityRfcLength);

  private static bool IsIndividual(RegisterCompanyDTO company) =>
    HasValidRfc(company, RegisterCompanyDTO.IndividualRfcLength);

  private static bool HasValidRfc(RegisterCompanyDTO company, int length) =>
    company.Rfc is { } rfc && rfc.Length == length && RfcFormat().IsMatch(rfc);

  [GeneratedRegex(@"\A[A-ZÑ&]{3,4}[0-9]{6}[A-Z0-9]{3}\z")]
  private static partial Regex RfcFormat();

  [GeneratedRegex(@"\A[A-Z]{4}[0-9]{6}[HMX][A-Z]{5}[A-Z0-9][0-9]\z")]
  private static partial Regex CurpFormat();

  [GeneratedRegex(@"\A[0-9]{3}\z")]
  private static partial Regex TaxRegimeFormat();
}
