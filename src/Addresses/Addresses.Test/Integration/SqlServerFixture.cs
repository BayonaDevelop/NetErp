using Addresses.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Testcontainers.MsSql;

namespace Addresses.Test.Integration;

[SetUpFixture]
public sealed class SqlServerFixture
{
  private const string DatabaseName = "addresses_test";

  private static readonly string[] TablesInDeletionOrder =
    ["Addresses", "Street", "Settlement", "SettlementType", "Locality", "Municipality", "City", "Country"];

  private static MsSqlContainer _container = null!;

  public static string ConnectionString { get; private set; } = string.Empty;

  [OneTimeSetUp]
  public async Task StartAsync()
  {
    _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-latest")
      .WithEnvironment("MSSQL_COLLATION", "SQL_Latin1_General_CP1_CI_AS")
      .Build();
    await _container.StartAsync(CancellationToken.None).ConfigureAwait(false);

    await ExecuteAsync(_container.GetConnectionString(), $"CREATE DATABASE [{DatabaseName}]").ConfigureAwait(false);
    ConnectionString = new SqlConnectionStringBuilder(_container.GetConnectionString())
    {
      InitialCatalog = DatabaseName,
      MultipleActiveResultSets = true
    }.ConnectionString;

    await ExecuteAsync("CREATE SCHEMA [addresses]").ConfigureAwait(false);
    await ExecuteAsync(await ReadSchemaAsync().ConfigureAwait(false)).ConfigureAwait(false);
  }

  [OneTimeTearDown]
  public async Task StopAsync()
  {
    await _container.DisposeAsync().ConfigureAwait(false);
  }

  public static AddressesDbContext CreateContext() =>
    new(new DbContextOptionsBuilder<AddressesDbContext>().UseSqlServer(ConnectionString).Options);

  public static async Task ResetAsync()
  {
    var statements = TablesInDeletionOrder.Select(table => $"DELETE FROM [addresses].[{table}];");
    await ExecuteAsync(string.Concat(statements)).ConfigureAwait(false);
  }

  public static async Task ExecuteAsync(string sql)
  {
    await ExecuteAsync(ConnectionString, sql).ConfigureAwait(false);
  }

  private static async Task ExecuteAsync(string connectionString, string sql)
  {
    var connection = new SqlConnection(connectionString);
    await using (connection.ConfigureAwait(false))
    {
      await connection.OpenAsync(CancellationToken.None).ConfigureAwait(false);
      var command = new SqlCommand(sql, connection);
      await using (command.ConfigureAwait(false))
      {
        await command.ExecuteNonQueryAsync(CancellationToken.None).ConfigureAwait(false);
      }
    }
  }

  private static async Task<string> ReadSchemaAsync()
  {
    var assembly = typeof(SqlServerFixture).Assembly;
    var resourceName = assembly.GetManifestResourceNames().Single(name => name.EndsWith("Schema.sql", StringComparison.Ordinal));
    using var reader = new StreamReader(assembly.GetManifestResourceStream(resourceName)!);
    return await reader.ReadToEndAsync(CancellationToken.None).ConfigureAwait(false);
  }
}
