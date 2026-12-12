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
