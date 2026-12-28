using Commons.ExceptionHandlers;
using Commons.Messaging.Contracts;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Commons.Messaging;

/// <summary>
/// Resultado de atender un mensaje: el valor obtenido o el motivo por el que no se obtuvo.
/// </summary>
public sealed record MessageResult<TValue>(
  MessageOutcome Outcome, IReadOnlyList<MessageErrorDTO> Errors, TValue? Value)
{
  /// <summary>
  /// Ejecuta la operación y convierte sus excepciones en una respuesta para quien envió el mensaje.
  /// </summary>
  public static async Task<MessageResult<TValue>> FromAsync(Func<Task<TValue>> operation, ILogger logger)
  {
    try
    {
      return new MessageResult<TValue>(MessageOutcome.Succeeded, [], await operation().ConfigureAwait(false));
    }
    catch (ValidationException exception)
    {
      return new MessageResult<TValue>(
        MessageOutcome.Rejected,
        [.. exception.Errors.Select(error => new MessageErrorDTO(error.PropertyName, error.ErrorMessage))],
        default);
    }
    catch (ServiceUnavailableException exception)
    {
      logger.LogError(exception, "The message could not be handled: a dependency is unavailable");
      return new MessageResult<TValue>(MessageOutcome.Unavailable, [], default);
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      logger.LogError(exception, "The message could not be handled");
      return new MessageResult<TValue>(MessageOutcome.Failed, [], default);
    }
  }
}
