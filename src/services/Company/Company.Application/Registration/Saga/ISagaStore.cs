namespace Company.Application.Registration.Saga;

public interface ISagaStore
{
  Task CreateAsync(CompanyRegistrationSaga saga, CancellationToken cancellationToken);

  Task<CompanyRegistrationSaga?> FindAsync(Guid id, CancellationToken cancellationToken);

  Task<IReadOnlyList<Guid>> ListPendingAsync(DateTime now, CancellationToken cancellationToken);

  /// <summary>
  /// Guarda en una sola transacción la saga, el cambio en la empresa y los mensajes que genera la transición.
  /// </summary>
  Task<SagaSaveResult> SaveAsync(CompanyRegistrationSaga saga, CancellationToken cancellationToken);
}
