using System.Net;
using Commons.Messaging.Contracts;
using Company.Application.Contracts;

namespace Company.Test.Integration;

[TestFixture]
[Category("HU4")]
public sealed class SaveCompanyTests : ApiTestBase
{
  [Test]
  public async Task SavesTheCompanyWithItsAddressAsync()
  {
    var request = TestData.NewCompany(TestData.IndividualRfc.ToLowerInvariant());
    request["curp"] = $" {TestData.Curp.ToLowerInvariant()} ";
    request["commercial_name"] = " Tienda ";
    request["tax_regime"] = "612";

    var response = await RegisterAsync(request, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created), response.Body.ToString());
    var companies = await TestData.ListCompaniesAsync(CancellationToken.None).ConfigureAwait(false);
    var company = companies.Single();
    Assert.That(
      (company.Id, company.Rfc, company.Curp, company.LegalName, company.CommercialName, company.TaxRegime,
        company.Status, company.AddressId),
      Is.EqualTo((response.Body.GetProperty("id").GetInt64(), TestData.IndividualRfc, TestData.Curp,
        TestData.LegalName, "Tienda", "612", 1, FakeBus.AddressId)));
  }

  [Test]
  public async Task SavesMissingOptionalDataAsNullAsync()
  {
    var request = TestData.NewCompany();
    request["curp"] = " ";
    request["commercial_name"] = string.Empty;

    await RegisterAsync(request, CancellationToken.None).ConfigureAwait(false);

    var companies = await TestData.ListCompaniesAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That((companies.Single().Curp, companies.Single().CommercialName), Is.EqualTo(((string?)null, (string?)null)));
  }

  [TestCase(null, "Ya existe una empresa con ese RFC.")]
  [TestCase("en-US", "A company with that RFC already exists.")]
  [Category("FR-005")]
  public async Task OnlyOneOfTwoSimultaneousRegistrationsSucceedsAsync(string? language, string message)
  {
    TaskCompletionSource bothArrived = new(TaskCreationOptions.RunContinuationsAsynchronously);
    var arrivals = 0;
    Bus.AnswerWith<RegisterAddress>(order =>
    {
      if (Interlocked.Increment(ref arrivals) == 2)
      {
        bothArrived.SetResult();
      }

      return null;
    });

    var first = RegisterAsync(TestData.NewCompany(), CancellationToken.None, language);
    var second = RegisterAsync(TestData.NewCompany(), CancellationToken.None, language);
    await bothArrived.Task.ConfigureAwait(false);
    await Task.WhenAll(Bus.Sent.OfType<RegisterAddress>().Select(AnswerAsync)).ConfigureAwait(false);
    var responses = await Task.WhenAll(first, second).ConfigureAwait(false);

    Assert.That(
      responses.Select(response => response.Status),
      Is.EquivalentTo([HttpStatusCode.Created, HttpStatusCode.BadRequest]));
    var rejected = responses.Single(response => response.Status == HttpStatusCode.BadRequest);
    Assert.That(rejected.Errors("rfc"), Is.EqualTo([message]));
    Assert.That(Bus.Sent.OfType<ReleaseAddress>().Count(), Is.EqualTo(1));
    var companies = await TestData.ListCompaniesAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(companies, Has.Count.EqualTo(1));
  }

  private async Task AnswerAsync(RegisterAddress order) =>
    await Bus.AnswerAsync(
        new AddressRegistered(order.SagaId, MessageOutcome.Succeeded, [], FakeBus.AddressId), CancellationToken.None)
      .ConfigureAwait(false);
}
