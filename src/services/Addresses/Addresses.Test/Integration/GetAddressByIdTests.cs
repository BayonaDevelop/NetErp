using System.Net;
using System.Text.Json;
using Addresses.Domain.Entities;

namespace Addresses.Test.Integration;

[TestFixture]
public sealed class GetAddressByIdTests : ApiTestBase
{
  private const long MissingStreetId = 999999;

  private Hierarchy _hierarchy = null!;
  private Address _address = null!;

  [SetUp]
  public async Task CreateAddressAsync()
  {
    _hierarchy = await TestData.CreateHierarchyAsync(CancellationToken.None).ConfigureAwait(false);
    _address = new Address
    {
      StreetId = _hierarchy.StreetId,
      StreetAId = _hierarchy.StreetId,
      ZipCode = TestData.ZipCode,
      ExternalNumber = "123"
    };
    await TestData.SaveAsync([_address], CancellationToken.None).ConfigureAwait(false);
  }

  [Test]
  public async Task ReturnsTheAddressWithItsHierarchyAsync()
  {
    var response = await GetAsync($"/{_address.Id}", CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.Multiple(() =>
    {
      AssertIdentifier("id", _address.Id);
      AssertIdentifier("country_id", TestData.CountryId);
      AssertIdentifier("state_id", TestData.StateId);
      AssertIdentifier("municipality_id", _hierarchy.MunicipalityId);
      AssertIdentifier("locality_id", _hierarchy.LocalityId);
      AssertIdentifier("settlement_id", _hierarchy.SettlementId);
      AssertIdentifier("settlement_type_id", _hierarchy.SettlementTypeId);
      AssertIdentifier("street_id", _hierarchy.StreetId);
      AssertIdentifier("street_a_id", _hierarchy.StreetId);
      Assert.That(response.Body.GetProperty("street_b_id").ValueKind, Is.EqualTo(JsonValueKind.Null));
      AssertText("street_name", TestData.StreetName);
      AssertText("street_a_name", TestData.StreetName);
      AssertText("street_b_name", null);
      AssertText("settlement_name", TestData.SettlementName);
      AssertText("settlement_type_name", TestData.SettlementTypeName);
      Assert.That(response.Body.GetProperty("zip_code").GetString(), Is.EqualTo(TestData.ZipCode));
      Assert.That(response.Body.GetProperty("external_number").GetString(), Is.EqualTo("123"));
      Assert.That(response.Body.GetProperty("internal_number").ValueKind, Is.EqualTo(JsonValueKind.Null));
      Assert.That(response.Body.GetProperty("indications").ValueKind, Is.EqualTo(JsonValueKind.Null));
    });

    void AssertIdentifier(string property, long expected) =>
      Assert.That(response.Body.GetProperty(property).GetInt64(), Is.EqualTo(expected), property);

    void AssertText(string property, string? expected) =>
      Assert.That(response.Body.GetProperty(property).GetString(), Is.EqualTo(expected), property);
  }

  [Test]
  public async Task EachStreetKeepsItsOwnNameAsync()
  {
    var streetA = new Street { Name = "Calle A", SettlementId = _hierarchy.SettlementId };
    var streetB = new Street { Name = "Calle B", SettlementId = _hierarchy.SettlementId };
    var address = new Address { StreetId = _hierarchy.StreetId, StreetA = streetA, StreetB = streetB };
    await TestData.SaveAsync([address], CancellationToken.None).ConfigureAwait(false);

    var response = await GetAsync($"/{address.Id}", CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.Multiple(() =>
    {
      Assert.That(response.Body.GetProperty("street_name").GetString(), Is.EqualTo(TestData.StreetName));
      Assert.That(response.Body.GetProperty("street_a_name").GetString(), Is.EqualTo(streetA.Name));
      Assert.That(response.Body.GetProperty("street_b_name").GetString(), Is.EqualTo(streetB.Name));
    });
  }

  [TestCase(null, "No encontrado", "No se encontró la dirección solicitada.")]
  [TestCase("en-US", "Not found", "The requested address was not found.")]
  public async Task UnknownAddressIsNotFoundAsync(string? language, string title, string detail)
  {
    var response = await GetAsync("/999999", CancellationToken.None, language: language).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.NotFound));
      Assert.That(response.Title, Is.EqualTo(title));
      Assert.That(response.Detail, Is.EqualTo(detail));
    });
  }

  [TestCase(null, "Petición mal formada")]
  [TestCase("en-US", "Malformed request")]
  public async Task NonNumericIdentifierIsAMalformedRequestAsync(string? language, string title)
  {
    var response = await GetAsync("/abc", CancellationToken.None, language: language).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.Title, Is.EqualTo(title));
  }

  [TestCase("Street")]
  [TestCase("Settlement")]
  [TestCase("Locality")]
  [TestCase("Municipality")]
  [TestCase("City")]
  [TestCase("Country")]
  public async Task MissingLevelIsAnInconsistentDataErrorAsync(string table)
  {
    await SqlServerFixture
      .ExecuteAsync("ALTER TABLE [addresses].[City] NOCHECK CONSTRAINT [fk_cicy_country]", CancellationToken.None)
      .ConfigureAwait(false);
    await SqlServerFixture.ExecuteAsync($"DELETE FROM [addresses].[{table}]", CancellationToken.None)
      .ConfigureAwait(false);

    var response = await GetAsync($"/{_address.Id}", CancellationToken.None).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.InternalServerError));
      Assert.That(response.Title, Is.EqualTo("Datos inconsistentes"));
      Assert.That(response.Detail, Is.EqualTo("Los datos solicitados están incompletos."));
    });
  }

  [Test]
  public async Task MissingSettlementTypeOnlyLeavesItsNameEmptyAsync()
  {
    await SqlServerFixture.ExecuteAsync("DELETE FROM [addresses].[SettlementType]", CancellationToken.None)
      .ConfigureAwait(false);

    var response = await GetAsync($"/{_address.Id}", CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.Multiple(() =>
    {
      Assert.That(response.Body.GetProperty("settlement_type_id").GetInt64(), Is.EqualTo(_hierarchy.SettlementTypeId));
      Assert.That(response.Body.GetProperty("settlement_type_name").ValueKind, Is.EqualTo(JsonValueKind.Null));
    });
  }

  [TestCase(MissingStreetId, null, "street_a")]
  [TestCase(null, MissingStreetId, "street_b")]
  public async Task MissingReferenceStreetOnlyLeavesItsNameEmptyAsync(long? streetAId, long? streetBId, string street)
  {
    var address = new Address { StreetId = _hierarchy.StreetId, StreetAId = streetAId, StreetBId = streetBId };
    await TestData.SaveAsync([address], CancellationToken.None).ConfigureAwait(false);

    var response = await GetAsync($"/{address.Id}", CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.Multiple(() =>
    {
      Assert.That(response.Body.GetProperty($"{street}_id").GetInt64(), Is.EqualTo(MissingStreetId));
      Assert.That(response.Body.GetProperty($"{street}_name").ValueKind, Is.EqualTo(JsonValueKind.Null));
    });
  }
}
