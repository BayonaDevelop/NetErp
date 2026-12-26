namespace Commons.Messaging.Contracts;

public interface ILocalizedMessage : ISagaMessage
{
  string Language { get; }
}
