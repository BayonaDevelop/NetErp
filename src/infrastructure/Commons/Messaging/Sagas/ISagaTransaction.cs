namespace Commons.Messaging.Sagas;

public interface ISagaTransaction : IAsyncDisposable
{
  Task CommitAsync(CancellationToken cancellationToken);
}
