using Company.Application.Dto.Requests;
using Company.Application.Dto.Responses;
using Company.Application.Queries;
using Company.Application.Validators;
using FluentValidation.Results;
using Saga.Contracts;

namespace Company.Test.Unit;

[TestFixture]
[Category("HU1")]
public sealed class RegisterCompanyValidatorTests
{
  private const string LegalEntityRfc = "ABC010203AB1";
  private const string IndividualRfc = "GOCA800101AB1";
  private const string Curp = "GOCA800101HJCNRN09";

  private static readonly Dictionary<string, TaxRegimeDTO> Regimes = new()
  {
    ["601"] = new TaxRegimeDTO(AppliesToIndividuals: false, AppliesToLegalEntities: true),
    ["612"] = new TaxRegimeDTO(AppliesToIndividuals: true, AppliesToLegalEntities: false),
    ["626"] = new TaxRegimeDTO(AppliesToIndividuals: true, AppliesToLegalEntities: true)
  };

  private static readonly RegisterCompanyDTO ValidCompany = new()
  {
    Rfc = LegalEntityRfc,
    LegalName = "Comercializadora ABC",
    TaxRegime = "601",
    Address = new CompanyAddressDTO(),
    User = new CompanyUserDTO { Email = "ana@empresa.mx", Password = "Secreta123" }
  };

  private int _userValidations;
  private bool _companyExists;
  private MessageErrorDTO[] _userErrors = [];

  [SetUp]
  public void Reset()
  {
    _userValidations = 0;
    _companyExists = false;
    _userErrors = [];
  }

  [TestCase(LegalEntityRfc, "601")]
  [TestCase(IndividualRfc, "612")]
  [TestCase(LegalEntityRfc, "626")]
  [TestCase(IndividualRfc, "626")]
  [TestCase("  abc010203ab1 ", "601")]
  [TestCase("Ñ&C010203AB1", "601")]
  public async Task AcceptsAValidCompanyAsync(string rfc, string taxRegime)
  {
    var errors = await ValidateAsync(ValidCompany with { Rfc = rfc, TaxRegime = taxRegime }).ConfigureAwait(false);

    Assert.That(errors, Is.Empty);
  }

  [TestCase(null, "El RFC es obligatorio.")]
  [TestCase("   ", "El RFC es obligatorio.")]
  [TestCase("ABC010203AB", "El RFC no tiene un formato válido.")]
  [TestCase("ABCDE010203AB1", "El RFC no tiene un formato válido.")]
  [TestCase("ABC01020AAB1", "El RFC no tiene un formato válido.")]
  public async Task RejectsAnInvalidRfcAsync(string? rfc, string message)
  {
    var errors = await ValidateAsync(ValidCompany with { Rfc = rfc }).ConfigureAwait(false);

    AssertSingle(errors, "Rfc", message);
  }

  [Test]
  public async Task RejectsAnExistingCompanyAsync()
  {
    _companyExists = true;

    var errors = await ValidateAsync(ValidCompany).ConfigureAwait(false);

    AssertSingle(errors, "Rfc", "Ya existe una empresa con ese RFC.");
  }

  [TestCase(null, "El régimen fiscal es obligatorio.")]
  [TestCase("", "El régimen fiscal es obligatorio.")]
  [TestCase("60", "El régimen fiscal debe tener 3 dígitos.")]
  [TestCase("6O1", "El régimen fiscal debe tener 3 dígitos.")]
  [TestCase("999", "El régimen fiscal no existe en el catálogo del SAT.")]
  [TestCase("612", "El régimen fiscal no corresponde al tipo de persona del RFC.")]
  public async Task RejectsAnInvalidTaxRegimeAsync(string? taxRegime, string message)
  {
    var errors = await ValidateAsync(ValidCompany with { TaxRegime = taxRegime }).ConfigureAwait(false);

    AssertSingle(errors, "TaxRegime", message);
  }

  [Test]
  public async Task RejectsALegalEntityRegimeForAnIndividualAsync()
  {
    var errors = await ValidateAsync(ValidCompany with { Rfc = IndividualRfc }).ConfigureAwait(false);

    AssertSingle(errors, "TaxRegime", "El régimen fiscal no corresponde al tipo de persona del RFC.");
  }

  [TestCase(LegalEntityRfc, "601", "   ", null)]
  [TestCase(LegalEntityRfc, "601", Curp, "La CURP solo aplica a personas físicas.")]
  [TestCase(IndividualRfc, "612", " goca800101hjcnrn09 ", null)]
  [TestCase(IndividualRfc, "612", null, null)]
  [TestCase(IndividualRfc, "612", "GOCA800101", "La CURP no tiene un formato válido.")]
  public async Task ChecksTheCurpAsync(string rfc, string taxRegime, string? curp, string? message)
  {
    var company = ValidCompany with { Rfc = rfc, TaxRegime = taxRegime, Curp = curp };

    var errors = await ValidateAsync(company).ConfigureAwait(false);

    if (message is null)
    {
      Assert.That(errors, Is.Empty);
    }
    else
    {
      AssertSingle(errors, "Curp", message);
    }
  }

  [Test]
  public async Task AnInvalidRfcIsNotComparedWithTheTypeOfPersonAsync()
  {
    var company = ValidCompany with { Rfc = "X", Curp = "Y", TaxRegime = "612" };

    var errors = await ValidateAsync(company).ConfigureAwait(false);

    Assert.That(
      errors.Select(error => error.ErrorMessage),
      Is.EquivalentTo(["El RFC no tiene un formato válido.", "La CURP no tiene un formato válido."]));
  }

  [Test]
  public async Task ReportsEveryMissingFieldWithoutAskingForTheUserAsync()
  {
    var errors = await ValidateAsync(new RegisterCompanyDTO { LegalName = "   " }).ConfigureAwait(false);

    Assert.That(
      errors.Select(error => error.PropertyName),
      Is.EquivalentTo(["Rfc", "LegalName", "TaxRegime", "Address", "User"]));
    Assert.That(_userValidations, Is.Zero);
  }

  [Test]
  [Category("HU2")]
  public async Task ReportsTheUserErrorsWithTheCompanyErrorsAsync()
  {
    _userErrors = [new MessageErrorDTO("User.Email", "correo"), new MessageErrorDTO("User.Password", "contraseña")];

    var errors = await ValidateAsync(ValidCompany with { LegalName = null }).ConfigureAwait(false);

    Assert.That(
      errors.Select(error => error.PropertyName), Is.EquivalentTo(["LegalName", "User.Email", "User.Password"]));
  }

  private async Task<IReadOnlyList<ValidationFailure>> ValidateAsync(RegisterCompanyDTO company)
  {
    var validator = new RegisterCompanyValidator(new StubMediator(Answer), TestLocalizer.Create());
    var result = await validator.ValidateAsync(company, CancellationToken.None).ConfigureAwait(false);
    return result.Errors;
  }

  private object? Answer(object request)
  {
    switch (request)
    {
      case CompanyExistsQuery:
        return _companyExists;
      case GetTaxRegimeQuery query:
        return Regimes.GetValueOrDefault(query.Code);
      default:
        _userValidations++;
        return _userErrors;
    }
  }

  private static void AssertSingle(IReadOnlyList<ValidationFailure> errors, string property, string message) =>
    Assert.That(
      errors.Select(error => (error.PropertyName, error.ErrorMessage)), Is.EqualTo([(property, message)]));
}
