using Microsoft.Extensions.DependencyInjection;
using Saga.Orchestration;

namespace Saga.AppServices;

public static class SagaServicesExtensions
{
  /// <summary>
  /// Registra una saga que dirige el servicio: su almacén, la espera de su resultado y la recuperación de las
  /// vencidas. La spec registra sus <see cref="SagaTimeouts"/>.
  /// </summary>
  public static IServiceCollection RegistrationOfSaga<TSaga, TStore>(this IServiceCollection services)
    where TSaga : class, ISaga<TSaga>
    where TStore : class, ISagaStore<TSaga> =>
    services
      .AddScoped<ISagaStore<TSaga>, TStore>()
      .AddScoped<SagaWaiter<TSaga>>()
      .AddScoped<SagaRecovery<TSaga>>()
      .AddHostedService<SagaRecoveryService<TSaga>>();
}
