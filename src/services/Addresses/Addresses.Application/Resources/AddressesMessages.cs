using System.Resources;

namespace Addresses.Application.Resources;

public static class AddressesMessages
{
  public const string AddressNotFound = nameof(AddressNotFound);
  public const string CountryIdRequired = nameof(CountryIdRequired);
  public const string StateIdRequired = nameof(StateIdRequired);
  public const string MunicipalityIdRequired = nameof(MunicipalityIdRequired);
  public const string LocalityIdRequired = nameof(LocalityIdRequired);
  public const string SettlementIdRequired = nameof(SettlementIdRequired);
  public const string IdentifierNotNumeric = nameof(IdentifierNotNumeric);
  public const string IdentifierOutOfRange = nameof(IdentifierOutOfRange);
  public const string StreetRequired = nameof(StreetRequired);
  public const string StreetNameRequired = nameof(StreetNameRequired);
  public const string SettlementNameRequired = nameof(SettlementNameRequired);
  public const string SettlementTypeIdRequired = nameof(SettlementTypeIdRequired);
  public const string LocalityNotFound = nameof(LocalityNotFound);
  public const string SettlementTypeNotFound = nameof(SettlementTypeNotFound);
  public const string ZipCodeTooLong = nameof(ZipCodeTooLong);
  public const string InternalNumberTooLong = nameof(InternalNumberTooLong);
  public const string ExternalNumberTooLong = nameof(ExternalNumberTooLong);
  public const string NameDescription = nameof(NameDescription);
  public const string CountryIdDescription = nameof(CountryIdDescription);
  public const string StateIdDescription = nameof(StateIdDescription);
  public const string MunicipalityIdDescription = nameof(MunicipalityIdDescription);
  public const string LocalityIdDescription = nameof(LocalityIdDescription);
  public const string SettlementIdDescription = nameof(SettlementIdDescription);
  public const string AddressIdDescription = nameof(AddressIdDescription);
  public const string GetCountriesSummary = nameof(GetCountriesSummary);
  public const string GetCountriesDescription = nameof(GetCountriesDescription);
  public const string GetStatesSummary = nameof(GetStatesSummary);
  public const string GetStatesDescription = nameof(GetStatesDescription);
  public const string GetMunicipalitiesSummary = nameof(GetMunicipalitiesSummary);
  public const string GetMunicipalitiesDescription = nameof(GetMunicipalitiesDescription);
  public const string GetLocalitiesSummary = nameof(GetLocalitiesSummary);
  public const string GetLocalitiesDescription = nameof(GetLocalitiesDescription);
  public const string GetSettlementTypesSummary = nameof(GetSettlementTypesSummary);
  public const string GetSettlementTypesDescription = nameof(GetSettlementTypesDescription);
  public const string GetSettlementsSummary = nameof(GetSettlementsSummary);
  public const string GetSettlementsDescription = nameof(GetSettlementsDescription);
  public const string GetStreetsSummary = nameof(GetStreetsSummary);
  public const string GetStreetsDescription = nameof(GetStreetsDescription);
  public const string CreateAddressSummary = nameof(CreateAddressSummary);
  public const string CreateAddressDescription = nameof(CreateAddressDescription);
  public const string GetAddressByIdSummary = nameof(GetAddressByIdSummary);
  public const string GetAddressByIdDescription = nameof(GetAddressByIdDescription);

  public static ResourceManager Resources { get; } =
    new(typeof(AddressesMessages).FullName!, typeof(AddressesMessages).Assembly);
}
