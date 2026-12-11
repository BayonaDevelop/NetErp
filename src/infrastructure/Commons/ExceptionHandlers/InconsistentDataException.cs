namespace Commons.ExceptionHandlers;

public sealed class InconsistentDataException(string message) : Exception(message);
