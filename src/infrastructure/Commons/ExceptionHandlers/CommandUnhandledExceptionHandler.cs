using Commons.Mediator;

namespace Commons.ExceptionHandlers;

public sealed class CommandUnhandledExceptionHandler<TCommand, TResult> : IPipelineBehavior<TCommand, TResult>
  where TCommand : ICommand<TResult>
{
  public async Task<TResult> HandleAsync(
    TCommand request, Func<Task<TResult>> next, CancellationToken cancellationToken)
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
