using Microsoft.Extensions.DependencyInjection;

namespace Commons.Mediator;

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
