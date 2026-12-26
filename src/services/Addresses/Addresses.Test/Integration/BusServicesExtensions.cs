using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Addresses.Test.Integration;

internal static class BusServicesExtensions
{
  private static readonly string[] BusNamespaces = ["MassTransit", "Wolverine", "JasperFx", "Commons.Messaging"];

  /// <summary>
  /// Quita los servicios que conectan con el bus al arrancar; el resto del registro queda igual.
  /// </summary>
  public static IServiceCollection RemoveBusConnection(this IServiceCollection services)
  {
    foreach (var service in services.Where(ConnectsToTheBus).ToList())
    {
      services.Remove(service);
    }

    return services;
  }

  private static bool ConnectsToTheBus(ServiceDescriptor service)
  {
    if (service.IsKeyedService || service.ServiceType != typeof(IHostedService))
    {
      return false;
    }

    var type = service.ImplementationType
      ?? service.ImplementationInstance?.GetType()
      ?? service.ImplementationFactory!.Method.DeclaringType;
    var name = type!.FullName!;
    return BusNamespaces.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal));
  }
}
