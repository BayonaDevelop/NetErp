using System.Collections.Concurrent;
using Commons.Messaging;
using Commons.Messaging.Contracts;

namespace Identity.Test.Integration;

/// <summary>
/// Sustituye al bus: guarda las respuestas que enviaría el servicio.
/// </summary>
public sealed class CapturingMessageSender : IMessageSender
{
  private readonly ConcurrentQueue<ISagaMessage> _sent = new();

  public IReadOnlyCollection<ISagaMessage> Sent => _sent;

  public bool IsUnavailable { get; set; }

  public async Task SendAsync(ISagaMessage message, CancellationToken cancellationToken)
  {
    if (IsUnavailable)
    {
      throw new TimeoutException("El bus no responde.");
    }

    _sent.Enqueue(message);
    await Task.CompletedTask.ConfigureAwait(false);
  }
}
