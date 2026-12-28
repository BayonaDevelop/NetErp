namespace Saga.Orchestration;

/// <summary>
/// Tiempos de espera de la petición que inicia una saga. Los valores los define cada spec.
/// </summary>
public abstract record SagaTimeouts
{
  public required TimeSpan Request { get; init; }

  public required TimeSpan PollingInterval { get; init; }
}
