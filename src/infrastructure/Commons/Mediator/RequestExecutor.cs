using Microsoft.Extensions.DependencyInjection;

namespace Commons.Mediator;

internal abstract class RequestExecutor<TResult>
{
  public abstract Task<TResult> ExecuteAsync(
    object request, IServiceProvider services, CancellationToken cancellationToken);

  protected static async Task<TResult> RunPipelineAsync<TRequest>(
    TRequest request, Func<Task<TResult>> handler, IServiceProvider services, CancellationToken cancellationToken)
  {
    var pipeline = services
      .GetServices<IPipelineBehavior<TRequest, TResult>>()
      .Reverse()
      .Aggregate(handler, (next, behavior) => () => behavior.HandleAsync(request, next, cancellationToken));
    return await pipeline().ConfigureAwait(false);
  }
}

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

internal sealed class QueryExecutor<TQuery, TResult> : RequestExecutor<TResult>
  where TQuery : IQuery<TResult>
{
  public override async Task<TResult> ExecuteAsync(
    object request, IServiceProvider services, CancellationToken cancellationToken)
  {
    var query = (TQuery)request;
    var handler = services.GetRequiredService<IQueryHandler<TQuery, TResult>>();
    return await RunPipelineAsync(
      query, () => handler.HandleAsync(query, cancellationToken), services, cancellationToken).ConfigureAwait(false);
  }
}
