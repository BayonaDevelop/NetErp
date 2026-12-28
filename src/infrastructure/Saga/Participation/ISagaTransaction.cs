namespace Saga.Participation;

public interface ISagaTransaction : IAsyncDisposable
{
  Task CommitAsync(CancellationToken cancellationToken);
}
