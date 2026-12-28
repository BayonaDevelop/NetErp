using System.Globalization;
using Commons.ExceptionHandlers;
using Commons.Mediator;
using Company.Application.Contracts;
using Company.Application.Saga;
using Saga.Contracts;
using Saga.Messaging;
using Saga.Orchestration;

namespace Company.Application.Commands;

public sealed class ValidateAdministratorCommandHandler(
  ISagaStore<CompanyRegistrationSaga> store, IMessageSender sender, SagaWaiter<CompanyRegistrationSaga> waiter, RegistrationContext registration,
  RegistrationTimeouts timeouts, TimeProvider clock)
  : ICommandHandler<ValidateAdministratorCommand, IReadOnlyList<MessageErrorDTO>>
{
  private const string AdministratorRole = "ADMIN";

  public async Task<IReadOnlyList<MessageErrorDTO>> HandleAsync(
    ValidateAdministratorCommand command, CancellationToken cancellationToken)
  {
    var language = CultureInfo.CurrentUICulture.Name;
    var user = command.User;
    var saga = CompanyRegistrationSaga.Begin(language, user.Email, clock.GetUtcNow().UtcDateTime);
    await store.CreateAsync(saga, cancellationToken).ConfigureAwait(false);
    await SendAsync(
        new ValidateUser(saga.Id, language, user.Email, user.Password, AdministratorRole), cancellationToken)
      .ConfigureAwait(false);

    var answered = await waiter
      .WaitAsync(saga.Id, IsAnswered, timeouts.UserValidation, cancellationToken)
      .ConfigureAwait(false);
    registration.SagaId = saga.Id;
    return answered.Failure switch
    {
      null => [],
      { Reason: SagaFailureReason.Rejected } rejection => rejection.Errors,
      var failure => throw failure.ToException()
    };
  }

  private async Task SendAsync(ValidateUser message, CancellationToken cancellationToken)
  {
    using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    limit.CancelAfter(timeouts.UserValidation);
    try
    {
      await sender.SendAsync(message, limit.Token).ConfigureAwait(false);
    }
    catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
    {
      throw new ServiceUnavailableException(exception);
    }
  }

  private static bool IsAnswered(CompanyRegistrationSaga saga) =>
    saga.IsUserValidated || string.Compare(saga.Status, SagaStatus.Running, StringComparison.Ordinal) != 0;
}
