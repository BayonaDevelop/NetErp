using Commons.Mediator;

namespace Commons.ExceptionHandlers;

public sealed class QueryUnhandledExceptionHandler<TQuery, TResult> : IPipelineBehavior<TQuery, TResult>
  where TQuery : IQuery<TResult>
{
  public async Task<TResult> HandleAsync(
    TQuery request, Func<Task<TResult>> next, CancellationToken cancellationToken)
  {
    try
    {
      return await next().ConfigureAwait(false);
    }
    catch (Exception exception) when (DatabaseFailure.IsCauseOf(exception))
    {
      throw new ServiceUnavailableException(exception);
    }
  }
}
