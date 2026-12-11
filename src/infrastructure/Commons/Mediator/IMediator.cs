namespace Commons.Mediator;

public interface IMediator
{
  Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken);

  Task<TResult> QueryAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken);
}
