using Commons.Mediator;

namespace Commons.ExceptionHandlers;

public sealed class QueryValidationExceptionHandler<TQuery, TResult> : IPipelineBehavior<TQuery, TResult>
  where TQuery : IQuery<TResult>
{
  public async Task<TResult> HandleAsync(
    TQuery request, Func<Task<TResult>> next, CancellationToken cancellationToken) =>
    await next().ConfigureAwait(false);
}
