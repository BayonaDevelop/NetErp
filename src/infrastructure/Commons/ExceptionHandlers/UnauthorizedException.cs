namespace Commons.ExceptionHandlers;

public sealed class UnauthorizedException(string messageKey) : Exception(messageKey)
{
  public string MessageKey { get; } = messageKey;
}
