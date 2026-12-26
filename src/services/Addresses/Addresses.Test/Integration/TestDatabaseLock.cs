using System.Data;
using Microsoft.Data.SqlClient;

namespace Addresses.Test.Integration;

/// <summary>
/// Reserva la base para un solo proyecto de pruebas a la vez: si hay otro en curso, espera a que termine,
/// porque todos borran y vuelven a crear las tablas del esquema messaging. SQL Server lo libera al cerrarse la conexión.
/// </summary>
internal sealed class TestDatabaseLock : IAsyncDisposable
{
  private const string Resource = "NetErp.Test";
  private const int TimeoutInSeconds = 600;

  private readonly SqlConnection _connection;

  private TestDatabaseLock(SqlConnection connection) => _connection = connection;

  public static async Task<TestDatabaseLock> AcquireAsync(string connectionString, CancellationToken cancellationToken)
  {
    var builder = new SqlConnectionStringBuilder(connectionString) { Pooling = false };
    var databaseLock = new TestDatabaseLock(new SqlConnection(builder.ConnectionString));
    try
    {
      await databaseLock.WaitAsync(cancellationToken).ConfigureAwait(false);
      return databaseLock;
    }
    catch
    {
      await databaseLock.DisposeAsync().ConfigureAwait(false);
      throw;
    }
  }

  public async ValueTask DisposeAsync() => await _connection.DisposeAsync().ConfigureAwait(false);

  private async Task WaitAsync(CancellationToken cancellationToken)
  {
    await _connection.OpenAsync(cancellationToken).ConfigureAwait(false);
    var command = new SqlCommand("sp_getapplock", _connection)
    {
      CommandType = CommandType.StoredProcedure,
      CommandTimeout = TimeoutInSeconds + 10
    };
    await using (command.ConfigureAwait(false))
    {
      command.Parameters.AddWithValue("@Resource", Resource);
      command.Parameters.AddWithValue("@LockMode", "Exclusive");
      command.Parameters.AddWithValue("@LockOwner", "Session");
      command.Parameters.AddWithValue("@LockTimeout", TimeoutInSeconds * 1000);
      var result = command.Parameters.Add("@Result", SqlDbType.Int);
      result.Direction = ParameterDirection.ReturnValue;
      await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
      if ((int)result.Value < 0)
      {
        throw new InvalidOperationException(
          $"Otra ejecución de {Resource} sigue usando la base de pruebas después de {TimeoutInSeconds} segundos.");
      }
    }
  }
}
