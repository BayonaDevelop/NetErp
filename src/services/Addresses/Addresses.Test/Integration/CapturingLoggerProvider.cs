using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Addresses.Test.Integration;

public sealed class CapturingLoggerProvider : ILoggerProvider
{
  private readonly ConcurrentQueue<string> _entries = new();

  public IReadOnlyCollection<string> Entries => _entries;

  public ILogger CreateLogger(string categoryName) => new CapturingLogger(_entries);

  public void Dispose()
  {
  }
}
