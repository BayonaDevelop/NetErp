using Commons.Messaging;
using Commons.Messaging.MassTransit;
using Commons.Messaging.Sagas;
using Commons.Messaging.Wolverine;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Commons.AppServices;

public static class MessagingServicesExtensions
{
  /// <summary>
  /// Registra la mensajería de un servicio que participa en sagas ajenas.
  /// </summary>
  public static IServiceCollection RegistrationOfMessaging<TContext>(
    this IServiceCollection services, IConfiguration configuration, Action<MessagingBuilder> configure)
    where TContext : DbContext
  {
    var (settings, messaging) = AddCommonServices(services, configuration, configure);
    services.AddScoped<ISagaOperationStore, SagaOperationStore<TContext>>();
    if (settings.Provider == MessagingProvider.Wolverine)
    {
      WolverineRegistration.AddParticipant(services, settings, messaging);
    }
    else
    {
      MassTransitRegistration.AddParticipant(services, settings, messaging);
    }

    return services;
  }

  /// <summary>
  /// Registra la mensajería de un servicio que orquesta una saga: guarda los mensajes en el outbox de su base.
  /// </summary>
  public static IServiceCollection RegistrationOfOrchestratorMessaging<TContext>(
    this IServiceCollection services, IConfiguration configuration, string specName,
    Action<MessagingBuilder> configure) where TContext : DbContext
  {
    var (settings, messaging) = AddCommonServices(services, configuration, configure);
    if (settings.Provider == MessagingProvider.Wolverine)
    {
      WolverineRegistration.AddOrchestrator<TContext>(
        services, settings, messaging, configuration.GetConnectionString(specName)!);
    }
    else
    {
      MassTransitRegistration.AddOrchestrator<TContext>(services, settings, messaging);
    }

    return services;
  }

  private static (MessagingSettings Settings, MessagingBuilder Messaging) AddCommonServices(
    IServiceCollection services, IConfiguration configuration, Action<MessagingBuilder> configure)
  {
    var settings = MessagingSettings.Read(configuration);
    MessagingBuilder messaging = new();
    configure(messaging);
    services.TryAddSingleton(TimeProvider.System);
    services.AddSingleton(settings);
    services.AddSingleton(messaging);
    services.AddSingleton<MessageDispatcher>();
    return (settings, messaging);
  }
}
