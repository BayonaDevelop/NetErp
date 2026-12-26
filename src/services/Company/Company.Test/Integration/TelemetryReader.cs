using System.Collections.Concurrent;
using System.Diagnostics;

namespace Company.Test.Integration;

/// <summary>
/// Reúne todo el texto de las trazas: nombre, etiquetas, estado y eventos.
/// </summary>
internal sealed class TelemetryReader : IDisposable
{
  private readonly ConcurrentQueue<string> _entries = new();
  private readonly ActivityListener _listener;

  public TelemetryReader()
  {
    _listener = new ActivityListener
    {
      ShouldListenTo = _ => true,
      Sample = (ref _) => ActivitySamplingResult.AllDataAndRecorded,
      ActivityStopped = Read
    };
    ActivitySource.AddActivityListener(_listener);
  }

  public IReadOnlyCollection<string> Entries => _entries;

  public void Dispose() => _listener.Dispose();

  private void Read(Activity activity)
  {
    var tags = activity.TagObjects.Concat(activity.Events.SelectMany(item => item.Tags));
    _entries.Enqueue(
      $"{activity.DisplayName} {activity.StatusDescription} {string.Join(' ', tags.Select(tag => $"{tag.Key}={tag.Value}"))}");
  }
}
