using Azure.Messaging.ServiceBus.Administration;
using Commons.Messaging;
using Commons.Messaging.Contracts;
using Company.Application.Contracts;
using Microsoft.Extensions.Configuration;

namespace Company.Test.Integration.Broker;

/// <summary>
/// Crea en el bus las colas de los mensajes con un prefijo único y las borra al terminar.
/// </summary>
[Category("Broker")]
public abstract class BrokerTestBase
{
  private static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(15);

  private readonly List<string> _queues = [];

  private ServiceBusAdministrationClient _administration = null!;

  internal BrokerSettings Broker { get; private set; } = null!;

  [OneTimeSetUp]
  public async Task CreateQueuesAsync()
  {
    var configuration = new ConfigurationBuilder()
      .AddUserSecrets(SqlServerFixture.UserSecretsId)
      .AddEnvironmentVariables()
      .Build();
    var bus = configuration.GetSection(AzureServiceBusSettings.SectionName).Get<AzureServiceBusSettings>();
    if (string.IsNullOrWhiteSpace(bus?.ConnectionString))
    {
      throw new InvalidOperationException(
        "Falta AzureServiceBus:ConnectionString. Consulta specs/003-company/quickstart.md.");
    }

    Broker = new BrokerSettings($"test-{Guid.CreateVersion7():N}-", bus);
    _administration = new ServiceBusAdministrationClient(
      bus.IsEmulator ? bus.AdministrationConnectionString : bus.ConnectionString);
    var messages = typeof(RegisterAddress).Assembly.GetExportedTypes()
      .Where(type => type.IsClass && type.IsAssignableTo(typeof(ISagaMessage)));
    foreach (var message in messages)
    {
      await CreateQueueAsync(QueueNames.For(message, Broker.QueuePrefix)).ConfigureAwait(false);
    }
  }

  [OneTimeTearDown]
  public async Task DeleteQueuesAsync()
  {
    foreach (var queue in _queues)
    {
      await _administration.DeleteQueueAsync(queue, CancellationToken.None).ConfigureAwait(false);
    }
  }

  private async Task CreateQueueAsync(string name)
  {
    CreateQueueOptions options = new(name)
    {
      LockDuration = TimeSpan.FromMinutes(1),
      MaxDeliveryCount = 5,
      DefaultMessageTimeToLive = TimeSpan.FromHours(1)
    };
    using CancellationTokenSource limit = new(ConnectionTimeout);
    try
    {
      await _administration.CreateQueueAsync(options, limit.Token).ConfigureAwait(false);
    }
    catch (Exception exception)
    {
      throw new InvalidOperationException(
        "El bus de AzureServiceBus:ConnectionString no responde. Arranca el emulador con \"docker compose up -d azure-service-bus\" o excluye estas pruebas con --filter TestCategory!=Broker.",
        exception);
    }

    _queues.Add(name);
  }
}
