using Commons.Messaging.Contracts;

namespace Commons.Messaging;

/// <summary>
/// Declara los mensajes que atiende y los que envía un servicio.
/// </summary>
public sealed class MessagingBuilder
{
  private readonly List<Type> _handled = [];
  private readonly List<MessageRoute> _routes = [];

  public IReadOnlyList<Type> Handled => _handled;

  public IReadOnlyList<MessageRoute> Routes => _routes;

  public MessagingBuilder Handles<TMessage>() where TMessage : class, ISagaMessage
  {
    _handled.Add(typeof(TMessage));
    return this;
  }

  public MessagingBuilder Sends<TMessage>(TimeSpan? timeToLive = null) where TMessage : class, ISagaMessage
  {
    _routes.Add(new MessageRoute(typeof(TMessage), UsesOutbox: false, timeToLive));
    return this;
  }

  public MessagingBuilder SendsThroughOutbox<TMessage>() where TMessage : class, ISagaMessage
  {
    _routes.Add(new MessageRoute(typeof(TMessage), UsesOutbox: true, TimeToLive: null));
    return this;
  }

  public MessageRoute FindRoute(Type messageType) =>
    _routes.Find(route => route.MessageType == messageType)
    ?? throw new InvalidOperationException($"El servicio no declara el envío de {messageType.Name}.");
}
