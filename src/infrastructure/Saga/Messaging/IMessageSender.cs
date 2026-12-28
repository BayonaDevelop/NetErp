using Saga.Contracts;

namespace Saga.Messaging;

/// <summary>
/// Envía en el momento, sin guardar el mensaje. Si el bus no lo acepta, lanza la excepción.
/// </summary>
public interface IMessageSender
{
  Task SendAsync(ISagaMessage message, CancellationToken cancellationToken);
}
