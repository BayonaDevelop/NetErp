using Microsoft.Extensions.Hosting;
using Wolverine.Runtime;

namespace Commons.Messaging.Wolverine;

/// <summary>
/// Compila los manejadores al arrancar. Sin esto, Wolverine los compila con el primer mensaje, tarda varios
/// segundos y la primera saga vence.
/// </summary>
internal sealed class WolverineWarmUp(IWolverineRuntime runtime, MessagingBuilder messaging, MessagingSettings settings)
  : IHostedService
{
  public async Task StartAsync(CancellationToken cancellationToken)
  {
    var handlers = ((WolverineRuntime)runtime).Handlers;
    foreach (var message in messaging.Handled)
    {
      var queue = runtime.Endpoints.EndpointFor(new Uri($"asb://queue/{QueueNames.For(message, settings.QueuePrefix)}"));
      handlers.HandlerFor(message, queue!);
    }

    await Task.CompletedTask.ConfigureAwait(false);
  }

  public async Task StopAsync(CancellationToken cancellationToken) =>
    await Task.CompletedTask.ConfigureAwait(false);
}
