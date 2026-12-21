namespace Commons.ExceptionHandlers;

public sealed class TooManyRequestsException(string messageKey) : Exception(messageKey)
{
  public string MessageKey { get; } = messageKey;
}
