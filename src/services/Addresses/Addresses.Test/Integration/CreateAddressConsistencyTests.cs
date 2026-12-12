using System.Net;

namespace Addresses.Test.Integration;

[TestFixture]
public sealed class CreateAddressConsistencyTests : CreateAddressTestBase
{
  [Test]
  public async Task IdenticalAddressReturnsTheExistingIdentifierAsync()
  {
    var body = AddressBody(StreetBody("Roble", "Nueva Esperanza"), streetA: StreetBody());
    var first = await PostAsync(body, CancellationToken.None).ConfigureAwait(false);
    body["indications"] = "  Portón negro ";

    var second = await PostAsync(body, CancellationToken.None).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(first.Status, Is.EqualTo(HttpStatusCode.Created));
      Assert.That(second.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(second.Location, Is.Null);
      Assert.That(
        second.Body.GetProperty("id").GetInt64(), Is.EqualTo(first.Body.GetProperty("id").GetInt64()));
    });
    await AssertCountsAsync(settlements: 2, streets: 2, addresses: 1, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  public async Task MissingAndBlankValuesAreTheSameAsync()
  {
    var body = AddressBody(StreetBody());
    body["internal_number"] = null;
    body["indications"] = null;
    await PostAsync(body, CancellationToken.None).ConfigureAwait(false);
    body["internal_number"] = string.Empty;
    body["indications"] = "  ";

    var response = await PostAsync(body, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
  }

  [TestCase("zip_code", null)]
  [TestCase("internal_number", "4b")]
  [TestCase("external_number", "124")]
  [TestCase("indications", "Portón blanco")]
  [TestCase("indications", null)]
  public async Task AddressWithOneDifferentValueIsAnotherAddressAsync(string property, string? value)
  {
    var body = AddressBody(StreetBody());
    await PostAsync(body, CancellationToken.None).ConfigureAwait(false);
    body[property] = value;

    var response = await PostAsync(body, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created));
  }

  [TestCase("street_a")]
  [TestCase("street_b")]
  public async Task AddressWithADifferentReferenceStreetIsAnotherAddressAsync(string property)
  {
    var body = AddressBody(StreetBody());
    await PostAsync(body, CancellationToken.None).ConfigureAwait(false);
    body[property] = StreetBody();

    var response = await PostAsync(body, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created));
    await AssertCountsAsync(settlements: 1, streets: 1, addresses: 2, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  public async Task NothingIsSavedWhenTheAddressFailsAsync()
  {
    await SqlServerFixture
      .ExecuteAsync(
        "ALTER TABLE [addresses].[Addresses] ADD CONSTRAINT [CK_Failure] CHECK ([ExternalNumber] <> '123')",
        CancellationToken.None)
      .ConfigureAwait(false);
    try
    {
      var response = await PostAsync(AddressBody(StreetBody("Roble", "Nueva Esperanza")), CancellationToken.None)
        .ConfigureAwait(false);

      Assert.That((int)response.Status, Is.GreaterThanOrEqualTo(500));
      await AssertCountsAsync(settlements: 1, streets: 1, addresses: 0, CancellationToken.None).ConfigureAwait(false);
    }
    finally
    {
      await SqlServerFixture
        .ExecuteAsync("ALTER TABLE [addresses].[Addresses] DROP CONSTRAINT [CK_Failure]", CancellationToken.None)
        .ConfigureAwait(false);
    }
  }
}
