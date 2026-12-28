using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Commons.Messaging.MassTransit;

internal static class MassTransitRegistration
{
  private const int MaximumDeliveryCount = 5;
  private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(1);

  public static void AddParticipant(
    IServiceCollection services, MessagingSettings settings, MessagingBuilder messaging) =>
    Add(services, settings, messaging, configureOutbox: null);

  public static void AddOrchestrator<TContext>(
    IServiceCollection services, MessagingSettings settings, MessagingBuilder messaging) where TContext : DbContext
  {
    services.AddScoped<IMessageOutbox, MassTransitOutbox<TContext>>();
    Add(services, settings, messaging, bus => bus.AddEntityFrameworkOutbox<TContext>(outbox =>
    {
      outbox.UseSqlServer();
      outbox.UseBusOutbox();
      outbox.DisableInboxCleanupService();
    }));
  }

  private static void Add(
    IServiceCollection services, MessagingSettings settings, MessagingBuilder messaging,
    Action<IBusRegistrationConfigurator>? configureOutbox)
  {
    services.AddScoped<IMessageSender, MassTransitSender>();
    services.AddMassTransit(bus =>
    {
      foreach (var message in messaging.Handled)
      {
        bus.AddConsumer(ConsumerOf(message));
      }

      configureOutbox?.Invoke(bus);
      bus.UsingAzureServiceBus((context, serviceBus) =>
      {
        Connect(serviceBus, settings.ServiceBus);
        foreach (var message in messaging.Handled)
        {
          Listen(serviceBus, context, message, settings);
        }
      });
    });
  }

  private static void Connect(IServiceBusBusFactoryConfigurator serviceBus, AzureServiceBusSettings settings)
  {
    var client = new ServiceBusClient(settings.ConnectionString);
    var administration = new ServiceBusAdministrationClient(
      settings.IsEmulator ? settings.AdministrationConnectionString : settings.ConnectionString);
    serviceBus.Host(new Uri($"sb://{client.FullyQualifiedNamespace}"), client, administration);
  }

  private static void Listen(
    IServiceBusBusFactoryConfigurator serviceBus, IBusRegistrationContext context, Type message,
    MessagingSettings settings) =>
    serviceBus.ReceiveEndpoint(QueueNames.For(message, settings.QueuePrefix), endpoint =>
    {
      endpoint.ConfigureConsumeTopology = false;
      endpoint.LockDuration = LockDuration;
      endpoint.MaxDeliveryCount = MaximumDeliveryCount;
      endpoint.ConfigureDeadLetterQueueErrorTransport();
      endpoint.ConfigureDeadLetterQueueDeadLetterTransport();
      endpoint.ConfigureConsumer(context, ConsumerOf(message));
    });

  private static Type ConsumerOf(Type message) => typeof(MassTransitConsumer<>).MakeGenericType(message);
}
