using Commons.Messaging.Contracts;

namespace Commons.Messaging;

/// <summary>
/// Guarda los mensajes en la misma transacción que los cambios del DbContext: se envían solo si se confirma.
/// </summary>
public interface IMessageOutbox
{
  Task EnqueueAsync(ISagaMessage message, CancellationToken cancellationToken);

  /// <summary>
  /// Guarda los cambios pendientes, confirma la transacción abierta, si la hay, y envía los mensajes.
  /// </summary>
  Task CommitAsync(CancellationToken cancellationToken);
}
