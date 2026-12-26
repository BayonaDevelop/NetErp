namespace Commons.Messaging.Sagas;

/// <summary>
/// Lo que hizo un participante por cada saga, para reconocer mensajes repetidos o fuera de orden.
/// </summary>
public interface ISagaOperationStore
{
  /// <summary>
  /// Abre una transacción y espera su turno entre las que usan el mismo nombre de bloqueo.
  /// </summary>
  Task<ISagaTransaction> BeginAsync(string lockName, CancellationToken cancellationToken);

  Task<SagaOperation?> FindAsync(Guid sagaId, string operation, CancellationToken cancellationToken);

  Task AddAsync(SagaOperation operation, CancellationToken cancellationToken);

  Task ReleaseAsync(SagaOperation operation, CancellationToken cancellationToken);

  Task<bool> IsUsedByAnotherSagaAsync(SagaOperation operation, CancellationToken cancellationToken);
}
