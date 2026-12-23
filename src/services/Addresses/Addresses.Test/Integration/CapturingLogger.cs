using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Addresses.Test.Integration;

internal sealed class CapturingLogger(ConcurrentQueue<string> entries) : ILogger
{
  public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

  public bool IsEnabled(LogLevel logLevel) => true;

  public void Log<TState>(
    LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
  {
    var values = state is IEnumerable<KeyValuePair<string, object?>> pairs
      ? string.Join(' ', pairs.Select(pair => $"{pair.Key}={pair.Value}"))
      : string.Empty;
    entries.Enqueue($"{formatter(state, exception)} {values} {exception}");
  }
}
