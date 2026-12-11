namespace Commons.ExceptionHandlers;

public sealed class NotFoundException(string messageKey) : Exception(messageKey)
{
  public string MessageKey { get; } = messageKey;
}
