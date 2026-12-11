namespace Commons.ExceptionHandlers;

public sealed class ServiceUnavailableException(Exception innerException)
  : Exception(innerException.Message, innerException);
