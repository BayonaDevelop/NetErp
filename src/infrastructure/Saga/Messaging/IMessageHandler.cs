using Saga.Contracts;

namespace Saga.Messaging;

public interface IMessageHandler<in TMessage> where TMessage : class, ISagaMessage
{
  Task HandleAsync(TMessage message, CancellationToken cancellationToken);
}
