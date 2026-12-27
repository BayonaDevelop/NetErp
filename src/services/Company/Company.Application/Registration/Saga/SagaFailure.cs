using Commons.ExceptionHandlers;
using Commons.Messaging.Contracts;
using FluentValidation;
using FluentValidation.Results;

namespace Company.Application.Registration.Saga;

public sealed record SagaFailure(SagaFailureReason Reason, IReadOnlyList<MessageErrorDTO> Errors)
{
  public static readonly SagaFailure Unavailable = new(SagaFailureReason.Unavailable, []);

  public static SagaFailure Rejected(IEnumerable<MessageErrorDTO> errors) =>
    new(SagaFailureReason.Rejected, [.. errors]);

  /// <summary>
  /// Convierte la respuesta de un participante; sus campos son relativos a la sección que atiende.
  /// </summary>
  public static SagaFailure From(MessageOutcome outcome, IEnumerable<MessageErrorDTO> errors, string section) =>
    outcome switch
    {
      MessageOutcome.Rejected =>
        Rejected(errors.Select(error => error with { Field = $"{section}.{error.Field}" })),
      MessageOutcome.Unavailable => Unavailable,
      _ => new SagaFailure(SagaFailureReason.Inconsistent, [])
    };

  public Exception ToException() => Reason switch
  {
    SagaFailureReason.Rejected =>
      new ValidationException(Errors.Select(error => new ValidationFailure(error.Field, error.Message))),
    SagaFailureReason.Unavailable =>
      new ServiceUnavailableException(new TimeoutException("A participant of the registration is unavailable.")),
    _ => new InconsistentDataException("A participant of the registration failed.")
  };
}
