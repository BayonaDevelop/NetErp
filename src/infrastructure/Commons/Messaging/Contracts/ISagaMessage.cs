namespace Commons.Messaging.Contracts;

public interface ISagaMessage
{
  Guid SagaId { get; }
}
