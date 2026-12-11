namespace Commons.Mediator;

public sealed class Mediator(IServiceProvider services) : IMediator
{
  public async Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken) =>
    await ExecuteAsync<TResult>(typeof(CommandExecutor<,>), command, cancellationToken).ConfigureAwait(false);

  public async Task<TResult> QueryAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken) =>
    await ExecuteAsync<TResult>(typeof(QueryExecutor<,>), query, cancellationToken).ConfigureAwait(false);

  private async Task<TResult> ExecuteAsync<TResult>(
    Type executorType, object request, CancellationToken cancellationToken)
  {
    var closedType = executorType.MakeGenericType(request.GetType(), typeof(TResult));
    var executor = (RequestExecutor<TResult>)Activator.CreateInstance(closedType)!;
    return await executor.ExecuteAsync(request, services, cancellationToken).ConfigureAwait(false);
  }
}
