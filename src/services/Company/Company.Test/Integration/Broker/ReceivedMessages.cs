using System.Collections.Concurrent;
using Commons.Messaging.Contracts;

namespace Company.Test.Integration.Broker;

internal sealed class ReceivedMessages
{
  private readonly ConcurrentQueue<ISagaMessage> _messages = new();
  private readonly ConcurrentDictionary<Type, Func<ISagaMessage, ISagaMessage>> _answers = new();

  public void Add(ISagaMessage message) => _messages.Enqueue(message);

  public ISagaMessage[] Of(Guid sagaId) => [.. _messages.Where(message => message.SagaId == sagaId)];

  public string[] NamesOf(Guid sagaId) => [.. Of(sagaId).Select(message => message.GetType().Name).Distinct()];

  public void AnswerWith<TMessage>(Func<TMessage, ISagaMessage> answer) where TMessage : ISagaMessage =>
    _answers[typeof(TMessage)] = message => answer((TMessage)message);

  public ISagaMessage? FindAnswer(ISagaMessage message) =>
    _answers.TryGetValue(message.GetType(), out var answer) ? answer(message) : null;
}
