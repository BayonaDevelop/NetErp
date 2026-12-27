using Commons.Messaging;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Weasel.Core;
using Weasel.Core.Migrations;
using Wolverine.Persistence.Durability;

namespace Company.Test.Integration;

/// <summary>
/// Detecta si una versión nueva de las librerías necesita tablas distintas de las de messaging.sql.
/// </summary>
[TestFixture]
public sealed class MessagingScriptTests
{
  [Test]
  public void CanRunAgainOverTheExistingTables() =>
    Assert.That(
      async () => await SqlServerFixture.RunScriptAsync(SqlServerFixture.MessagingScript, CancellationToken.None)
        .ConfigureAwait(false),
      Throws.Nothing);

  [Test]
  public async Task MatchesTheTablesOfWolverineAsync()
  {
    using var factory = new CompanyApiFactory(CompanyApiFactory.Wolverine);
    var database = (IDatabase)factory.Services.GetRequiredService<IMessageStore>();

    var migration = await database.CreateMigrationAsync(CancellationToken.None).ConfigureAwait(false);

    Assert.That(
      migration.Deltas.Where(delta => delta.Difference != SchemaPatchDifference.None)
        .Select(delta => delta.SchemaObject.Identifier.QualifiedName),
      Is.Empty);
  }

  [Test]
  public async Task MatchesTheModelOfMassTransitAndTheSagasAsync()
  {
    var context = SqlServerFixture.CreateContext();
    await using (context.ConfigureAwait(false))
    {
      var tables = context.GetService<IDesignTimeModel>().Model.GetRelationalModel().Tables
        .Where(table => string.Compare(table.Schema, MessagingModelExtensions.Schema, StringComparison.Ordinal) == 0
          && !table.Name.StartsWith("wolverine", StringComparison.Ordinal))
        .ToList();
      var expected = tables.SelectMany(table => table.Columns.Select(Describe));

      var actual = await ReadColumnsAsync([.. tables.Select(table => table.Name)], CancellationToken.None)
        .ConfigureAwait(false);

      Assert.That(tables, Has.Count.EqualTo(4));
      Assert.That(actual, Is.EquivalentTo(expected));
    }
  }

  private static string Describe(IColumn column) =>
    $"{column.Table.Name}.{column.Name} {Normalize(column.StoreType)} {(column.IsNullable ? "NULL" : "NOT NULL")}";

  private static string Normalize(string storeType) =>
    string.Compare(storeType, "datetime2(7)", StringComparison.Ordinal) == 0 ? "datetime2" : storeType;

  private static async Task<IReadOnlyList<string>> ReadColumnsAsync(
    string[] tables, CancellationToken cancellationToken)
  {
    const string sql =
      """
      SELECT CONCAT(TABLE_NAME, '.', COLUMN_NAME, ' ',
        CASE WHEN DATA_TYPE = 'timestamp' THEN 'rowversion' ELSE DATA_TYPE END,
        CASE CHARACTER_MAXIMUM_LENGTH WHEN -1 THEN '(max)' ELSE '(' + CONVERT(varchar(10), CHARACTER_MAXIMUM_LENGTH) + ')' END,
        CASE IS_NULLABLE WHEN 'YES' THEN ' NULL' ELSE ' NOT NULL' END), TABLE_NAME
      FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = 'messaging'
      """;
    List<string> columns = [];
    var connection = new SqlConnection(SqlServerFixture.ConnectionString);
    await using (connection.ConfigureAwait(false))
    {
      await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
      var command = new SqlCommand(sql, connection);
      await using (command.ConfigureAwait(false))
      {
        var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        await using (reader.ConfigureAwait(false))
        {
          while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
          {
            if (tables.Contains(reader.GetString(1), StringComparer.Ordinal))
            {
              columns.Add(reader.GetString(0));
            }
          }
        }
      }
    }

    return columns;
  }
}
