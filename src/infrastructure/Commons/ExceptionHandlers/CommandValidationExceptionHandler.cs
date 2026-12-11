using Commons.Mediator;

namespace Commons.ExceptionHandlers;

public sealed class CommandValidationExceptionHandler<TCommand, TResult> : IPipelineBehavior<TCommand, TResult>
  where TCommand : ICommand<TResult>
{
  public async Task<TResult> HandleAsync(
    TCommand request, Func<Task<TResult>> next, CancellationToken cancellationToken) =>
    await next().ConfigureAwait(false);
}
