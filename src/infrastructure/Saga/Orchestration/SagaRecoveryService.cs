using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Saga.Orchestration;

/// <summary>
/// Revisa cada segundo las sagas sin respuesta: reenvía sus mensajes o las revierte.
/// </summary>
public sealed class SagaRecoveryService<TSaga>(
  IServiceScopeFactory scopes, ILogger<SagaRecoveryService<TSaga>> logger)
  : BackgroundService where TSaga : class, ISaga<TSaga>
{
  private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    using PeriodicTimer timer = new(Interval);
    while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
    {
      try
      {
        var scope = scopes.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
          await scope.ServiceProvider.GetRequiredService<SagaRecovery<TSaga>>().RunAsync(stoppingToken).ConfigureAwait(false);
        }
      }
      catch (Exception exception) when (exception is not OperationCanceledException)
      {
        logger.LogError(exception, "Saga recovery failed; it will be retried");
      }
    }
  }
}
