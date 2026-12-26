using System.Collections.Concurrent;
using Commons.Messaging;
using Commons.Messaging.Contracts;
using Company.Application.Contracts;

namespace Company.Test.Integration;

/// <summary>
/// Sustituye al bus y a los participantes: guarda lo enviado y entrega la respuesta que indique la prueba.
/// </summary>
public sealed class FakeBus(MessageDispatcher dispatcher)
{
  public const string PasswordHash = "hash-de-prueba";
  public const int AdministratorRoleId = 3;
  public const long AddressId = 7;

  public static readonly Guid UserId = Guid.Parse("0193f0a2-7c4e-7b1a-9d35-2f6e8a1c4b70");

  private readonly ConcurrentQueue<ISagaMessage> _sent = new();
  private readonly ConcurrentDictionary<Type, Func<ISagaMessage, ISagaMessage?>> _answers = new();
  private readonly ConcurrentDictionary<Type, bool> _failures = new();

  public IReadOnlyCollection<ISagaMessage> Sent => _sent;

  public IEnumerable<string> SentNames => _sent.Select(message => message.GetType().Name);

  public void Reset()
  {
    _sent.Clear();
    _failures.Clear();
    AnswerWith<ValidateUser>(message =>
      new UserValidated(message.SagaId, MessageOutcome.Succeeded, [], PasswordHash, AdministratorRoleId));
    AnswerWith<RegisterAddress>(message =>
      new AddressRegistered(message.SagaId, MessageOutcome.Succeeded, [], AddressId));
    AnswerWith<RegisterUser>(message => new UserRegistered(message.SagaId, MessageOutcome.Succeeded, [], UserId));
    AnswerWith<ReleaseUser>(message => new UserReleased(message.SagaId));
    AnswerWith<ReleaseAddress>(message => new AddressReleased(message.SagaId));
  }

  public void AnswerWith<TMessage>(Func<TMessage, ISagaMessage?> answer) where TMessage : ISagaMessage =>
    _answers[typeof(TMessage)] = message => answer((TMessage)message);

  public void Silence<TMessage>() where TMessage : ISagaMessage => AnswerWith<TMessage>(_ => null);

  public void FailToSend<TMessage>() where TMessage : ISagaMessage => _failures[typeof(TMessage)] = true;

  public void EnsureCanSend(ISagaMessage message)
  {
    if (_failures.ContainsKey(message.GetType()))
    {
      throw new TimeoutException("El bus no responde.");
    }
  }

  public async Task DeliverAsync(ISagaMessage message, CancellationToken cancellationToken)
  {
    EnsureCanSend(message);
    _sent.Enqueue(message);
    if (_answers[message.GetType()](message) is { } answer)
    {
      await AnswerAsync(answer, cancellationToken).ConfigureAwait(false);
    }
  }

  public async Task AnswerAsync(ISagaMessage answer, CancellationToken cancellationToken) =>
    await (answer switch
    {
      UserValidated message => dispatcher.DispatchAsync(message, cancellationToken),
      AddressRegistered message => dispatcher.DispatchAsync(message, cancellationToken),
      UserRegistered message => dispatcher.DispatchAsync(message, cancellationToken),
      UserReleased message => dispatcher.DispatchAsync(message, cancellationToken),
      AddressReleased message => dispatcher.DispatchAsync(message, cancellationToken),
      _ => throw new NotSupportedException(answer.GetType().Name)
    }).ConfigureAwait(false);
}
