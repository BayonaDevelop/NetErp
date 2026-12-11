namespace Commons.Mediator;

public interface IPipelineBehavior<in TRequest, TResult>
{
  Task<TResult> HandleAsync(TRequest request, Func<Task<TResult>> next, CancellationToken cancellationToken);
}
