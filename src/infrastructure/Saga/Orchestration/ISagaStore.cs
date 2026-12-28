namespace Saga.Orchestration;

public interface ISagaStore<TSaga> where TSaga : class, ISaga<TSaga>
{
  Task CreateAsync(TSaga saga, CancellationToken cancellationToken);

  Task<TSaga?> FindAsync(Guid id, CancellationToken cancellationToken);

  Task<IReadOnlyList<Guid>> ListPendingAsync(DateTime now, CancellationToken cancellationToken);

  /// <summary>
  /// Guarda en una sola transacción la saga, los datos propios de la spec y los mensajes que genera la transición.
  /// </summary>
  Task<SagaSaveResult> SaveAsync(TSaga saga, CancellationToken cancellationToken);
}
