using System.Collections.Concurrent;
using Saga.Contracts;
using Saga.Messaging;

namespace Addresses.Test.Integration;

/// <summary>
/// Sustituye al bus: guarda las respuestas que enviaría el servicio.
/// </summary>
public sealed class CapturingMessageSender : IMessageSender
{
  private readonly ConcurrentQueue<ISagaMessage> _sent = new();

  public IReadOnlyCollection<ISagaMessage> Sent => _sent;

  public async Task SendAsync(ISagaMessage message, CancellationToken cancellationToken)
  {
    _sent.Enqueue(message);
    await Task.CompletedTask.ConfigureAwait(false);
  }
}
