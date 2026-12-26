using Addresses.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Addresses.Test.Integration;

[SetUpFixture]
public sealed class SqlServerFixture
{
  private const string UserSecretsId = "neterp-addresses";
  private const string TestConnectionKey = "ConnectionStrings:AddressesTest";
  private const string ConnectionKey = "ConnectionStrings:Addresses";
  private const string TestDatabaseSuffix = "-test";
  private const string Collation = "SQL_Latin1_General_CP1_CI_AS";

  private static readonly string[] TablesInDeletionOrder =
    ["Addresses", "Street", "Settlement", "SettlementType", "Locality", "Municipality", "City", "Country"];

  private TestDatabaseLock? _databaseLock;

  public static string ConnectionString { get; private set; } = string.Empty;

  [OneTimeSetUp]
  public async Task StartAsync()
  {
    var connectionString = ReadTestConnectionString();
    await EnsureCollationAsync(connectionString, CancellationToken.None).ConfigureAwait(false);
    _databaseLock = await TestDatabaseLock.AcquireAsync(connectionString, CancellationToken.None).ConfigureAwait(false);
    ConnectionString = connectionString;
    await DropSchemaAsync(CancellationToken.None).ConfigureAwait(false);
    await ExecuteAsync("CREATE SCHEMA [addresses]", CancellationToken.None).ConfigureAwait(false);
    await ExecuteAsync(
        "IF SCHEMA_ID('messaging') IS NULL EXEC('CREATE SCHEMA [messaging]')", CancellationToken.None)
      .ConfigureAwait(false);
    await ExecuteAsync(await ReadSchemaAsync(CancellationToken.None).ConfigureAwait(false), CancellationToken.None)
      .ConfigureAwait(false);
  }

  [OneTimeTearDown]
  public async Task StopAsync()
  {
    if (_databaseLock is null)
    {
      return;
    }

    await using (_databaseLock.ConfigureAwait(false))
    {
      await DropSchemaAsync(CancellationToken.None).ConfigureAwait(false);
    }
  }

  public static AddressesDbContext CreateContext() =>
    new(new DbContextOptionsBuilder<AddressesDbContext>().UseSqlServer(ConnectionString).Options);

  public static async Task ResetAsync(CancellationToken cancellationToken)
  {
    var statements = TablesInDeletionOrder.Select(table => $"DELETE FROM [addresses].[{table}];");
    await ExecuteAsync($"DELETE FROM [messaging].[SagaOperations]; {string.Concat(statements)}", cancellationToken)
      .ConfigureAwait(false);
  }

  public static async Task ExecuteAsync(string sql, CancellationToken cancellationToken)
  {
    var connection = new SqlConnection(ConnectionString);
    await using (connection.ConfigureAwait(false))
    {
      await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
      var command = new SqlCommand(sql, connection);
      await using (command.ConfigureAwait(false))
      {
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
      }
    }
  }

  /// <summary>
  /// Las pruebas borran las tablas de su base: solo se acepta una base exclusiva, terminada en "-test"
  /// y distinta de la de ConnectionStrings:Addresses.
  /// </summary>
  private static string ReadTestConnectionString()
  {
    var configuration = new ConfigurationBuilder()
      .AddUserSecrets(UserSecretsId)
      .AddEnvironmentVariables()
      .Build();
    var testConnection = configuration[TestConnectionKey];
    if (string.IsNullOrWhiteSpace(testConnection))
    {
      throw new InvalidOperationException($"Falta {TestConnectionKey}. Consulta specs/001-addresses/quickstart.md.");
    }

    var builder = new SqlConnectionStringBuilder(testConnection) { MultipleActiveResultSets = true };
    var database = builder.InitialCatalog;
    var developmentDatabase = new SqlConnectionStringBuilder(configuration[ConnectionKey] ?? string.Empty).InitialCatalog;
    if (!database.EndsWith(TestDatabaseSuffix, StringComparison.OrdinalIgnoreCase)
      || string.Compare(database, developmentDatabase, StringComparison.OrdinalIgnoreCase) == 0)
    {
      throw new InvalidOperationException(
        $"{TestConnectionKey} debe apuntar a una base exclusiva de pruebas, terminada en \"{TestDatabaseSuffix}\" y distinta de la de {ConnectionKey}. Base indicada: \"{database}\".");
    }

    return builder.ConnectionString;
  }

  private static async Task EnsureCollationAsync(string connectionString, CancellationToken cancellationToken)
  {
    var connection = new SqlConnection(connectionString);
    await using (connection.ConfigureAwait(false))
    {
      await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
      var command = new SqlCommand("SELECT CONVERT(nvarchar(128), DATABASEPROPERTYEX(DB_NAME(), 'Collation'))", connection);
      await using (command.ConfigureAwait(false))
      {
        var collation = (string?)await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (string.Compare(collation, Collation, StringComparison.Ordinal) != 0)
        {
          throw new InvalidOperationException(
            $"La base de pruebas debe usar la intercalación {Collation}; usa {collation}.");
        }
      }
    }
  }

  private static async Task DropSchemaAsync(CancellationToken cancellationToken)
  {
    var statements = TablesInDeletionOrder.Select(table => $"DROP TABLE IF EXISTS [addresses].[{table}];");
    await ExecuteAsync(
        $"{string.Concat(statements)} DROP SCHEMA IF EXISTS [addresses]; DROP TABLE IF EXISTS [messaging].[SagaOperations];",
        cancellationToken)
      .ConfigureAwait(false);
  }

  private static async Task<string> ReadSchemaAsync(CancellationToken cancellationToken)
  {
    var assembly = typeof(SqlServerFixture).Assembly;
    var resourceName = assembly.GetManifestResourceNames().Single(name => name.EndsWith("Schema.sql", StringComparison.Ordinal));
    using var reader = new StreamReader(assembly.GetManifestResourceStream(resourceName)!);
    return await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
  }
}
