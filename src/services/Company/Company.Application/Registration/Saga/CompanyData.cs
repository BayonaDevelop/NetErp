namespace Company.Application.Registration.Saga;

public sealed record CompanyData(
  string Rfc, string? Curp, string LegalName, string? CommercialName, string TaxRegime);
