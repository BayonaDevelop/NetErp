using Microsoft.Extensions.Logging;
using Saga.Contracts;

namespace Saga.Orchestration;

/// <summary>
/// Lo que los mecanismos generales necesitan de una saga. Cada spec define sus pasos, transiciones y plazos.
/// </summary>
public interface ISaga<TSaga> where TSaga : class, ISaga<TSaga>
{
  static abstract string SagaType { get; }

  static abstract TSaga Restore(SagaInstance instance);

  SagaInstance Instance { get; }

  IReadOnlyList<ISagaMessage> Messages { get; }

  bool IsReleaseStuck { get; }

  /// <summary>
  /// Atiende un plazo vencido. Devuelve falso si todavía no vence.
  /// </summary>
  bool Retry(DateTime now);

  /// <summary>
  /// Avisa de una reversión atascada con los identificadores de la spec, sin datos personales.
  /// </summary>
  void LogPendingRelease(ILogger logger);
}
