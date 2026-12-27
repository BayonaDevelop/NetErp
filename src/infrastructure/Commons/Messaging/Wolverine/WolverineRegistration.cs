using JasperFx;
using JasperFx.CodeGeneration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;
using Wolverine.AzureServiceBus;
using Wolverine.EntityFrameworkCore;
using Wolverine.SqlServer;

namespace Commons.Messaging.Wolverine;

internal static class WolverineRegistration
{
  public static void AddParticipant(
    IServiceCollection services, MessagingSettings settings, MessagingBuilder messaging) =>
    Add(services, settings, messaging, configureOutbox: null);

  public static void AddOrchestrator<TContext>(
    IServiceCollection services, MessagingSettings settings, MessagingBuilder messaging, string connectionString)
    where TContext : DbContext
  {
    services.AddScoped<IMessageOutbox, WolverineOutbox<TContext>>();
    Add(services, settings, messaging, options =>
    {
      options.PersistMessagesWithSqlServer(connectionString, MessagingModelExtensions.Schema);
      options.UseEntityFrameworkCoreTransactions();
    });
  }

  private static void Add(
    IServiceCollection services, MessagingSettings settings, MessagingBuilder messaging,
    Action<WolverineOptions>? configureOutbox)
  {
    services.AddScoped<IMessageSender, WolverineSender>();
    services.AddWolverine(ExtensionDiscovery.ManualOnly, options =>
    {
      options.ApplicationAssembly = typeof(WolverineRegistration).Assembly;
      options.CodeGeneration.TypeLoadMode = TypeLoadMode.Dynamic;
      options.UseRuntimeCompilation();
      options.AutoBuildMessageStorageOnStartup = AutoCreate.None;
      configureOutbox?.Invoke(options);
      Connect(options, settings.ServiceBus);
      options.Discovery.DisableConventionalDiscovery();
      foreach (var message in messaging.Handled)
      {
        Listen(options, message, settings);
      }

      foreach (var route in messaging.Routes)
      {
        Publish(options, route, settings);
      }
    });
    services.AddHostedService<WolverineWarmUp>();
  }

  private static void Connect(WolverineOptions options, AzureServiceBusSettings settings)
  {
    var transport = settings.IsEmulator
      ? options.UseAzureServiceBusEmulator(settings.ConnectionString, settings.AdministrationConnectionString)
      : options.UseAzureServiceBus(settings.ConnectionString);
    transport.SystemQueuesAreEnabled(false);
  }

  private static void Listen(WolverineOptions options, Type message, MessagingSettings settings)
  {
    options.Discovery.IncludeType(typeof(WolverineHandler<>).MakeGenericType(message));
    options.ListenToAzureServiceBusQueue(QueueNames.For(message, settings.QueuePrefix))
      .DisableDeadLetterQueueing()
      .DefaultIncomingMessage(message)
      .UseMassTransitInterop(_ => { })
      .ProcessInline();
  }

  private static void Publish(WolverineOptions options, MessageRoute route, MessagingSettings settings) =>
    options.Publish(publishing =>
    {
      var subscriber = publishing
        .Message(route.MessageType)
        .ToAzureServiceBusQueue(QueueNames.For(route.MessageType, settings.QueuePrefix))
        .UseInterop((_, mapper) => mapper.InteropWithMassTransit(MessageNameSerialization.Configure));
      if (route.UsesOutbox)
      {
        subscriber.UseDurableOutbox();
      }
      else
      {
        subscriber.SendInline();
      }
    });
}
