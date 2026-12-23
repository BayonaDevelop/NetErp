using System.Net;

namespace Addresses.Test.Integration;

[TestFixture]
[Category("HU8")]
public sealed class CreateAddressConsistencyTests : CreateAddressTestBase
{
  [Test]
  [Category("FR-017")]
  public async Task AnIdenticalAddressReturnsTheExistingIdentifierAsync()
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
      Assert.That(second.Number("id"), Is.EqualTo(first.Number("id")));
    });
    await AssertCountsAsync(settlements: 2, streets: 2, addresses: 1, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  [Category("FR-017")]
  public async Task MissingAndBlankValuesAreTheSameAsync()
  {
    string[] optional = ["internal_number", "external_number", "indications"];
    var missing = AddressBody(StreetBody());
    var blank = AddressBody(StreetBody());
    foreach (var property in optional)
    {
      missing[property] = null;
      blank[property] = "  ";
    }

    var first = await PostAsync(missing, CancellationToken.None).ConfigureAwait(false);
    var second = await PostAsync(blank, CancellationToken.None).ConfigureAwait(false);

    Assert.That(second.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(second.Number("id"), Is.EqualTo(first.Number("id")));
  }

  [TestCase("zip_code", null)]
  [TestCase("internal_number", "4b")]
  [TestCase("internal_number", null)]
  [TestCase("external_number", "124")]
  [TestCase("indications", "Porton negro")]
  [TestCase("indications", null)]
  [Category("FR-017")]
  public async Task AnAddressWithADifferentValueIsAnotherAddressAsync(string property, string? value)
  {
    var body = AddressBody(StreetBody());
    await PostAsync(body, CancellationToken.None).ConfigureAwait(false);
    body[property] = value;

    var response = await PostAsync(body, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created));
  }

  [TestCase("street_a")]
  [TestCase("street_b")]
  [Category("FR-017")]
  public async Task AnAddressWithADifferentReferenceStreetIsAnotherAddressAsync(string property)
  {
    var body = AddressBody(StreetBody());
    await PostAsync(body, CancellationToken.None).ConfigureAwait(false);
    body[property] = StreetBody();

    var response = await PostAsync(body, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created));
    await AssertCountsAsync(settlements: 1, streets: 1, addresses: 2, CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  [Category("FR-016")]
  public async Task NothingIsSavedWhenTheAddressFailsAsync()
  {
    await ExecuteAsync(
        "ALTER TABLE [addresses].[Addresses] ADD CONSTRAINT [CK_Failure] CHECK ([ExternalNumber] <> '123')")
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
      await ExecuteAsync("ALTER TABLE [addresses].[Addresses] DROP CONSTRAINT [CK_Failure]").ConfigureAwait(false);
    }
  }

  private static async Task ExecuteAsync(string sql) =>
    await SqlServerFixture.ExecuteAsync(sql, CancellationToken.None).ConfigureAwait(false);
}
