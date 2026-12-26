using System.Text.RegularExpressions;
using Company.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Company.Test.Integration;

[SetUpFixture]
public sealed partial class SqlServerFixture
{
  public const string UserSecretsId = "neterp-company";
  private const string TestConnectionKey = "ConnectionStrings:CompanyTest";
  private const string ConnectionKey = "ConnectionStrings:Company";
  public const string MessagingScript = "messaging.sql";

  private const string TestDatabaseSuffix = "-test";
  private const string Collation = "SQL_Latin1_General_CP1_CI_AS";

  private const string DropObjects =
    """
    DROP TABLE IF EXISTS [business].[Company];
    DROP TABLE IF EXISTS [sat].[TaxRegimes];
    DECLARE @sql nvarchar(max) =
      (SELECT STRING_AGG(CONVERT(nvarchar(max), [statement]), N' ') WITHIN GROUP (ORDER BY [step])
      FROM (
        SELECT 1, CONCAT(N'ALTER TABLE [messaging].', QUOTENAME(OBJECT_NAME(parent_object_id)), N' DROP CONSTRAINT ', QUOTENAME(name), N';')
        FROM sys.foreign_keys WHERE schema_id = SCHEMA_ID(N'messaging')
        UNION ALL
        SELECT 2, CONCAT(N'DROP TABLE [messaging].', QUOTENAME(name), N';') FROM sys.tables WHERE schema_id = SCHEMA_ID(N'messaging')
        UNION ALL
        SELECT 3, CONCAT(N'DROP PROCEDURE [messaging].', QUOTENAME(name), N';') FROM sys.procedures WHERE schema_id = SCHEMA_ID(N'messaging')
        UNION ALL
        SELECT 4, CONCAT(N'DROP TYPE [messaging].', QUOTENAME(name), N';') FROM sys.table_types WHERE schema_id = SCHEMA_ID(N'messaging')
      ) AS [objects] ([step], [statement]));
    EXEC sp_executesql @sql;
    """;

  private TestDatabaseLock? _databaseLock;

  public static string ConnectionString { get; private set; } = string.Empty;

  [OneTimeSetUp]
  public async Task StartAsync()
  {
    var connectionString = ReadTestConnectionString();
    await EnsureCollationAsync(connectionString, CancellationToken.None).ConfigureAwait(false);
    _databaseLock = await TestDatabaseLock.AcquireAsync(connectionString, CancellationToken.None).ConfigureAwait(false);
    ConnectionString = connectionString;
    await ExecuteAsync(DropObjects, CancellationToken.None).ConfigureAwait(false);
    await RunScriptAsync("Schema.sql", CancellationToken.None).ConfigureAwait(false);
    await RunScriptAsync(MessagingScript, CancellationToken.None).ConfigureAwait(false);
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
      await ExecuteAsync(DropObjects, CancellationToken.None).ConfigureAwait(false);
    }
  }

  public static CompanyDbContext CreateContext() =>
    new(new DbContextOptionsBuilder<CompanyDbContext>().UseSqlServer(ConnectionString).Options);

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
  /// y distinta de la de ConnectionStrings:Company.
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
      throw new InvalidOperationException($"Falta {TestConnectionKey}. Consulta specs/003-company/quickstart.md.");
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

  /// <summary>
  /// Ejecuta un script incrustado, separado en lotes por las líneas GO.
  /// </summary>
  public static async Task RunScriptAsync(string name, CancellationToken cancellationToken)
  {
    var script = await ReadScriptAsync(name, cancellationToken).ConfigureAwait(false);
    foreach (var batch in BatchSeparator().Split(script).Where(batch => !string.IsNullOrWhiteSpace(batch)))
    {
      await ExecuteAsync(batch, cancellationToken).ConfigureAwait(false);
    }
  }

  private static async Task<string> ReadScriptAsync(string name, CancellationToken cancellationToken)
  {
    var assembly = typeof(SqlServerFixture).Assembly;
    var resourceName = assembly.GetManifestResourceNames().Single(item => item.EndsWith(name, StringComparison.Ordinal));
    using var reader = new StreamReader(assembly.GetManifestResourceStream(resourceName)!);
    return await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
  }

  [GeneratedRegex(@"^GO\s*$", RegexOptions.Multiline)]
  private static partial Regex BatchSeparator();
}
