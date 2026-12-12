using Microsoft.Extensions.DependencyInjection;

namespace Commons.Mediator;

internal sealed class CommandExecutor<TCommand, TResult> : RequestExecutor<TResult>
  where TCommand : ICommand<TResult>
{
  public override async Task<TResult> ExecuteAsync(
    object request, IServiceProvider services, CancellationToken cancellationToken)
  {
    var command = (TCommand)request;
    var handler = services.GetRequiredService<ICommandHandler<TCommand, TResult>>();
    return await RunPipelineAsync(
      command, () => handler.HandleAsync(command, cancellationToken), services, cancellationToken).ConfigureAwait(false);
  }
}
