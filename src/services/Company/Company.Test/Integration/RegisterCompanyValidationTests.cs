using System.Net;

namespace Company.Test.Integration;

[TestFixture]
[Category("HU1")]
public sealed class RegisterCompanyValidationTests : ApiTestBase
{
  private const string ValidationError = "Error de validación";

  [Test]
  public async Task RejectsAnExistingRfcIgnoringCaseAndSpacesAsync()
  {
    var first = await RegisterAsync(TestData.NewCompany(), CancellationToken.None).ConfigureAwait(false);
    Assert.That(first.Status, Is.EqualTo(HttpStatusCode.Created), first.Body.ToString());

    var response = await RegisterAsync(TestData.NewCompany("  abc010203ab1 "), CancellationToken.None)
      .ConfigureAwait(false);

    AssertProblem(response, HttpStatusCode.BadRequest, ValidationError);
    Assert.That(response.ErrorKeys, Is.EqualTo(["rfc"]));
    Assert.That(response.Errors("rfc"), Is.EqualTo(["Ya existe una empresa con ese RFC."]));
    var companies = await TestData.ListCompaniesAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(companies, Has.Count.EqualTo(1));
    Assert.That(Bus.SentNames.Count(name => string.Compare(name, "RegisterAddress", StringComparison.Ordinal) == 0), Is.EqualTo(1));
  }

  [Test]
  public async Task ReportsEveryMissingFieldAndSectionAsync()
  {
    var response = await RegisterAsync("{}", CancellationToken.None).ConfigureAwait(false);

    AssertProblem(response, HttpStatusCode.BadRequest, ValidationError);
    Assert.That(response.ErrorKeys, Is.EquivalentTo(["rfc", "legal_name", "tax_regime", "address", "user"]));
    await AssertNothingWasSavedAsync().ConfigureAwait(false);
  }

  [TestCase("999", "El régimen fiscal no existe en el catálogo del SAT.")]
  [TestCase("612", "El régimen fiscal no corresponde al tipo de persona del RFC.")]
  public async Task RejectsAnInvalidTaxRegimeAsync(string taxRegime, string message)
  {
    var company = TestData.NewCompany();
    company["tax_regime"] = taxRegime;

    var response = await RegisterAsync(company, CancellationToken.None).ConfigureAwait(false);

    AssertProblem(response, HttpStatusCode.BadRequest, ValidationError);
    Assert.That(response.Errors("tax_regime"), Is.EqualTo([message]));
    Assert.That(Bus.SentNames, Is.EqualTo(["ValidateUser"]));
    await AssertNothingWasSavedAsync().ConfigureAwait(false);
  }

  [Test]
  public async Task AMalformedRequestIsRejectedAsync()
  {
    var response = await RegisterAsync("{", CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.ErrorKeys, Is.Empty);
  }
}
