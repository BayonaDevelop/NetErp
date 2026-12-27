using System.Text.Json;
using Commons.Messaging.Sagas;
using Company.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using CompanyEntity = Company.Domain.Entities.Company;

namespace Company.Test.Integration;

public static class TestData
{
  public const string LegalEntityRfc = "ABC010203AB1";
  public const string OtherRfc = "XYZ010203AB1";
  public const string IndividualRfc = "GOCA800101AB1";
  public const string Curp = "GOCA800101HJCNRN09";
  public const string LegalName = "Comercializadora ABC";
  public const string Email = "ana@empresa.mx";
  public const string Password = "Secreta123";
  public const string SettlementName = "Americana";
  public const string StreetName = "Av. Juárez";

  public static async Task ResetAsync(CancellationToken cancellationToken) =>
    await SqlServerFixture.ExecuteAsync(
        "DELETE FROM [business].[Company]; DELETE FROM [messaging].[SagaInstances]; DELETE FROM [messaging].[OutboxMessage]; DELETE FROM [messaging].[OutboxState]; DELETE FROM [messaging].[wolverine_outgoing_envelopes];",
        cancellationToken)
      .ConfigureAwait(false);

  public static Dictionary<string, object?> NewCompany(string? rfc = LegalEntityRfc) => new()
  {
    ["rfc"] = rfc,
    ["legal_name"] = LegalName,
    ["tax_regime"] = "601",
    ["address"] = new Dictionary<string, object?>
    {
      ["zip_code"] = "44160",
      ["external_number"] = "123",
      ["street"] = new Dictionary<string, object?>
      {
        ["name"] = StreetName,
        ["settlement_name"] = SettlementName,
        ["settlement_type_id"] = 1,
        ["locality_id"] = 35
      }
    },
    ["user"] = NewUser()
  };

  public static Dictionary<string, object?> NewUser() => new() { ["email"] = Email, ["password"] = Password };

  public static async Task<IReadOnlyList<CompanyEntity>> ListCompaniesAsync(CancellationToken cancellationToken) =>
    await QueryAsync(async (context, token) =>
      await context.Companies.AsNoTracking().OrderBy(company => company.Id).ToListAsync(token).ConfigureAwait(false),
      cancellationToken).ConfigureAwait(false);

  public static async Task<IReadOnlyList<SagaInstance>> ListSagasAsync(CancellationToken cancellationToken) =>
    await QueryAsync(async (context, token) =>
      await context.Sagas.AsNoTracking().OrderBy(saga => saga.CreatedAt).ToListAsync(token).ConfigureAwait(false),
      cancellationToken).ConfigureAwait(false);

  public static string[] DataProperties(SagaInstance saga) =>
  [
    .. JsonSerializer.Deserialize<JsonElement>(saga.Data!).EnumerateObject()
      .Where(property => property.Value.ValueKind is not (JsonValueKind.Null or JsonValueKind.False))
      .Select(property => property.Name)
  ];

  private static async Task<T> QueryAsync<T>(
    Func<CompanyDbContext, CancellationToken, Task<T>> query, CancellationToken cancellationToken)
  {
    var context = SqlServerFixture.CreateContext();
    await using (context.ConfigureAwait(false))
    {
      return await query(context, cancellationToken).ConfigureAwait(false);
    }
  }
}
