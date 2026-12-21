using Commons.Mediator;

namespace Identity.Test.Unit;

public sealed class StubMediator(Func<object, object> answer) : IMediator
{
  public Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken) =>
    Task.FromResult((TResult)answer(command));

  public Task<TResult> QueryAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken) =>
    Task.FromResult((TResult)answer(query));
}
