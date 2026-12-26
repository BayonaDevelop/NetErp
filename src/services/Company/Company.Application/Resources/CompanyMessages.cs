using System.Resources;

namespace Company.Application.Resources;

public static class CompanyMessages
{
  public const string RfcRequired = nameof(RfcRequired);
  public const string RfcInvalid = nameof(RfcInvalid);
  public const string CompanyAlreadyExists = nameof(CompanyAlreadyExists);
  public const string CurpInvalid = nameof(CurpInvalid);
  public const string CurpOnlyForIndividuals = nameof(CurpOnlyForIndividuals);
  public const string LegalNameRequired = nameof(LegalNameRequired);
  public const string TaxRegimeRequired = nameof(TaxRegimeRequired);
  public const string TaxRegimeInvalid = nameof(TaxRegimeInvalid);
  public const string TaxRegimeNotFound = nameof(TaxRegimeNotFound);
  public const string TaxRegimeNotAllowed = nameof(TaxRegimeNotAllowed);
  public const string AddressRequired = nameof(AddressRequired);
  public const string UserRequired = nameof(UserRequired);
  public const string RegisterCompanySummary = nameof(RegisterCompanySummary);
  public const string RegisterCompanyDescription = nameof(RegisterCompanyDescription);

  public static ResourceManager Resources { get; } =
    new(typeof(CompanyMessages).FullName!, typeof(CompanyMessages).Assembly);
}
