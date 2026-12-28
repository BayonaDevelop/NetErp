using Commons.ExceptionHandlers;
using Commons.Mediator;
using FluentValidation;
using Identity.Application.Contracts;
using Identity.Application.Dto.Requests;
using Identity.Application.Queries;
using Identity.Application.Security;
using Microsoft.Extensions.Logging;
using Saga.Messaging;

namespace Identity.Application.MessageHandlers;

/// <summary>
/// Valida un usuario nuevo sin guardarlo. El mensaje lleva la contraseña: nunca lanza excepciones, para que no
/// se vuelva a entregar ni termine en la cola de mensajes fallidos.
/// </summary>
public sealed class ValidateUserHandler(
  IMediator mediator, IValidator<UserCredentialsDTO> validator, IPasswordHashService passwords,
  IMessageSender sender, ILogger<ValidateUserHandler> logger) : IMessageHandler<ValidateUser>
{
  public async Task HandleAsync(ValidateUser message, CancellationToken cancellationToken)
  {
    var result = await MessageResult<ValidatedUser>
      .FromAsync(async () => await ValidateAsync(message, cancellationToken).ConfigureAwait(false), logger)
      .ConfigureAwait(false);
    try
    {
      await sender
        .SendAsync(
          new UserValidated(
            message.SagaId, result.Outcome, result.Errors, result.Value?.PasswordHash, result.Value?.RoleId),
          cancellationToken)
        .ConfigureAwait(false);
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      logger.LogError(exception, "The validation of saga {SagaId} could not be answered", message.SagaId);
    }
  }

  private async Task<ValidatedUser> ValidateAsync(ValidateUser message, CancellationToken cancellationToken)
  {
    var roleId = await mediator.QueryAsync(new FindRoleIdQuery(message.RoleName), cancellationToken)
      .ConfigureAwait(false)
      ?? throw new InconsistentDataException($"The role {message.RoleName} does not exist.");
    await validator
      .ValidateAndThrowAsync(
        new UserCredentialsDTO { Email = message.Email, Password = message.Password }, cancellationToken)
      .ConfigureAwait(false);
    return new ValidatedUser(passwords.Hash(message.Password!), roleId);
  }
}
