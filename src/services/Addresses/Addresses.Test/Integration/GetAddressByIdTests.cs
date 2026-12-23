using System.Net;
using Addresses.Domain.Entities;

namespace Addresses.Test.Integration;

[TestFixture]
[Category("HU9")]
public sealed class GetAddressByIdTests : ApiTestBase
{
  private const long MissingId = 999_999;

  private Hierarchy _hierarchy = null!;

  [SetUp]
  public async Task CreateHierarchyAsync() =>
    _hierarchy = await TestData.CreateHierarchyAsync(CancellationToken.None).ConfigureAwait(false);

  [Test]
  [Category("CA16")]
  [Category("FR-019")]
  public async Task ReturnsTheAddressWithItsHierarchyAndNamesAsync()
  {
    var address = new Address
    {
      StreetId = _hierarchy.StreetId,
      StreetA = new Street { Name = "Calle A", SettlementId = _hierarchy.SettlementId },
      StreetB = new Street { Name = "Calle B", SettlementId = _hierarchy.SettlementId },
      ZipCode = TestData.ZipCode,
      InternalNumber = "4B",
      ExternalNumber = "123",
      Indications = "Portón negro"
    };

    var response = await SaveAndGetAsync(address).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.Multiple(() =>
    {
      Assert.That(response.Number("id"), Is.EqualTo(address.Id));
      Assert.That(response.Number("country_id"), Is.EqualTo(TestData.CountryId));
      Assert.That(response.Number("state_id"), Is.EqualTo(TestData.StateId));
      Assert.That(response.Number("municipality_id"), Is.EqualTo(_hierarchy.MunicipalityId));
      Assert.That(response.Number("locality_id"), Is.EqualTo(_hierarchy.LocalityId));
      Assert.That(response.Number("settlement_id"), Is.EqualTo(_hierarchy.SettlementId));
      Assert.That(response.Text("settlement_name"), Is.EqualTo(TestData.SettlementName));
      Assert.That(response.Number("settlement_type_id"), Is.EqualTo(_hierarchy.SettlementTypeId));
      Assert.That(response.Text("settlement_type_name"), Is.EqualTo(TestData.SettlementTypeName));
      Assert.That(response.Number("street_id"), Is.EqualTo(_hierarchy.StreetId));
      Assert.That(response.Text("street_name"), Is.EqualTo(TestData.StreetName));
      Assert.That(response.Number("street_a_id"), Is.EqualTo(address.StreetA.Id));
      Assert.That(response.Text("street_a_name"), Is.EqualTo("Calle A"));
      Assert.That(response.Number("street_b_id"), Is.EqualTo(address.StreetB.Id));
      Assert.That(response.Text("street_b_name"), Is.EqualTo("Calle B"));
      Assert.That(response.Text("zip_code"), Is.EqualTo(TestData.ZipCode));
      Assert.That(response.Text("internal_number"), Is.EqualTo("4B"));
      Assert.That(response.Text("external_number"), Is.EqualTo("123"));
      Assert.That(response.Text("indications"), Is.EqualTo("Portón negro"));
    });
  }

  [Test]
  [Category("FR-019")]
  public async Task OptionalValuesAreEmptyAsync()
  {
    var response = await SaveAndGetAsync(
        new Address { StreetId = _hierarchy.StreetId, StreetAId = _hierarchy.StreetId })
      .ConfigureAwait(false);

    string[] empty = ["street_b_name", "zip_code", "internal_number", "external_number", "indications"];
    Assert.Multiple(() =>
    {
      Assert.That(response.Text("street_a_name"), Is.EqualTo(TestData.StreetName));
      Assert.That(response.Number("street_b_id"), Is.Null);
      Assert.That(empty.Select(response.Text), Is.All.Null);
    });
  }

  [Test]
  [Category("FR-020")]
  public async Task AnUnknownAddressIsNotFoundAsync()
  {
    var response = await GetAsync($"/{MissingId}", CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.NotFound));
    Assert.That(response.Detail, Is.EqualTo("No se encontró la dirección solicitada."));
  }

  [TestCase(null, "Petición mal formada")]
  [TestCase("en-US", "Malformed request")]
  public async Task ANonNumericIdentifierIsAMalformedRequestAsync(string? language, string title)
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
  [Category("FR-021")]
  public async Task AMissingLevelIsAnInconsistentDataErrorAsync(string table)
  {
    var address = new Address { StreetId = _hierarchy.StreetId };
    await TestData.SaveAsync([address], CancellationToken.None).ConfigureAwait(false);
    await ExecuteAsync("ALTER TABLE [addresses].[City] NOCHECK CONSTRAINT [fk_cicy_country]").ConfigureAwait(false);
    await ExecuteAsync($"DELETE FROM [addresses].[{table}]").ConfigureAwait(false);

    var response = await GetAsync($"/{address.Id}", CancellationToken.None).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.InternalServerError));
      Assert.That(response.Title, Is.EqualTo("Datos inconsistentes"));
      Assert.That(response.Detail, Is.EqualTo("Los datos solicitados están incompletos."));
    });
  }

  [Test]
  [Category("FR-021")]
  public async Task AMissingSettlementTypeOnlyLeavesItsNameEmptyAsync()
  {
    await ExecuteAsync("DELETE FROM [addresses].[SettlementType]").ConfigureAwait(false);

    var response = await SaveAndGetAsync(new Address { StreetId = _hierarchy.StreetId }).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(response.Number("settlement_type_id"), Is.EqualTo(_hierarchy.SettlementTypeId));
    Assert.That(response.Text("settlement_type_name"), Is.Null);
  }

  [TestCase(MissingId, null, "street_a")]
  [TestCase(null, MissingId, "street_b")]
  [Category("FR-021")]
  public async Task AMissingReferenceStreetOnlyLeavesItsNameEmptyAsync(long? streetAId, long? streetBId, string street)
  {
    var response = await SaveAndGetAsync(
        new Address { StreetId = _hierarchy.StreetId, StreetAId = streetAId, StreetBId = streetBId })
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(response.Number($"{street}_id"), Is.EqualTo(MissingId));
    Assert.That(response.Text($"{street}_name"), Is.Null);
  }

  private async Task<ApiResponse> SaveAndGetAsync(Address address)
  {
    await TestData.SaveAsync([address], CancellationToken.None).ConfigureAwait(false);
    return await GetAsync($"/{address.Id}", CancellationToken.None).ConfigureAwait(false);
  }

  private static async Task ExecuteAsync(string sql) =>
    await SqlServerFixture.ExecuteAsync(sql, CancellationToken.None).ConfigureAwait(false);
}
