using Commons.Mediator;

namespace Company.Test.Unit;

internal sealed class StubMediator(Func<object, object?> answer) : IMediator
{
  public async Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken) =>
    await Task.FromResult((TResult)answer(command)!).ConfigureAwait(false);

  public async Task<TResult> QueryAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken) =>
    await Task.FromResult((TResult)answer(query)!).ConfigureAwait(false);
}
