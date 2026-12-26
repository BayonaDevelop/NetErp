using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace Company.Test.Integration;

/// <summary>
/// Lee los mensajes que el outbox real entregó al bus: MassTransit los deja en su tabla y Wolverine los anota
/// en su telemetría.
/// </summary>
internal sealed partial class SentMessagesReader : IDisposable
{
  private const string MessageTypeTag = "messaging.message_type";

  private readonly ConcurrentQueue<string> _activities = new();
  private readonly ActivityListener _listener;

  public SentMessagesReader()
  {
    _listener = new ActivityListener
    {
      ShouldListenTo = source => string.Compare(source.Name, CompanyApiFactory.Wolverine, StringComparison.Ordinal) == 0,
      Sample = (ref _) => ActivitySamplingResult.AllData,
      ActivityStopped = activity =>
      {
        if (activity.GetTagItem(MessageTypeTag) is string type)
        {
          _activities.Enqueue(type.Split('.')[^1]);
        }
      }
    };
    ActivitySource.AddActivityListener(_listener);
  }

  public void Dispose() => _listener.Dispose();

  public async Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken)
  {
    List<string> names = [.. _activities];
    var connection = new SqlConnection(SqlServerFixture.ConnectionString);
    await using (connection.ConfigureAwait(false))
    {
      await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
      var command = new SqlCommand(
        "SELECT [MessageType] FROM [messaging].[OutboxMessage] ORDER BY [SequenceNumber]", connection);
      await using (command.ConfigureAwait(false))
      {
        var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        await using (reader.ConfigureAwait(false))
        {
          while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
          {
            names.Add(MessageName().Match(reader.GetString(0)).Groups[1].Value);
          }
        }
      }
    }

    return names;
  }

  [GeneratedRegex(@"^urn:message:\w+:(\w+)")]
  private static partial Regex MessageName();
}
