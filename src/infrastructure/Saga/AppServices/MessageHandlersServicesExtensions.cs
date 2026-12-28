using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Saga.Messaging;

namespace Saga.AppServices;

public static class MessageHandlersServicesExtensions
{
  /// <summary>
  /// Registra los manejadores de mensajes del proyecto Application de la spec.
  /// </summary>
  public static IServiceCollection RegistrationOfMessageHandlers(
    this IServiceCollection services, Assembly applicationAssembly)
  {
    var handlers =
      from type in applicationAssembly.GetExportedTypes()
      where type is { IsAbstract: false, IsInterface: false }
      from contract in type.GetInterfaces()
      where contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IMessageHandler<>)
      select (contract, type);
    foreach (var (contract, type) in handlers)
    {
      services.AddScoped(contract, type);
    }

    return services;
  }
}
