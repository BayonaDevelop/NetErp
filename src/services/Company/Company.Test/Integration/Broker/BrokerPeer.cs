using Addresses.Application.Contracts;
using Commons.AppServices;
using Commons.Messaging;
using Commons.Messaging.Contracts;
using Company.Infrastructure.Persistence;
using Identity.Application.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Company.Test.Integration.Broker;

/// <summary>
/// Un servicio mínimo conectado al bus con la librería indicada: guarda lo que recibe y, si se le indica, responde.
/// </summary>
internal sealed class BrokerPeer : IAsyncDisposable
{
  private readonly IHost _host;

  private BrokerPeer(IHost host) => _host = host;

  public ReceivedMessages Received => _host.Services.GetRequiredService<ReceivedMessages>();

  public static async Task<BrokerPeer> StartAsync(
    BrokerSettings broker, string provider, Action<MessagingBuilder> configure, CancellationToken cancellationToken)
  {
    var builder = Host.CreateApplicationBuilder();
    builder.Configuration.AddInMemoryCollection(broker.ToConfiguration(provider));
    builder.Services
      .AddSingleton<ReceivedMessages>()
      .AddScoped(typeof(IMessageHandler<>), typeof(PeerHandler<>))
      .RegistrationOfMessaging<CompanyDbContext>(builder.Configuration, configure);
    var host = builder.Build();
    await host.StartAsync(cancellationToken).ConfigureAwait(false);
    return new BrokerPeer(host);
  }

  /// <summary>
  /// Sustituye a Addresses e Identity: con sus propios contratos, atiende sus cinco mensajes y puede enviar
  /// sus respuestas.
  /// </summary>
  public static async Task<BrokerPeer> StartParticipantAsync(
    BrokerSettings broker, string provider, CancellationToken cancellationToken) =>
    await StartAsync(
        broker, provider,
        messaging => messaging
          .Handles<ValidateUser>()
          .Handles<RegisterAddress>()
          .Handles<RegisterUser>()
          .Handles<ReleaseUser>()
          .Handles<ReleaseAddress>()
          .Sends<UserValidated>()
          .Sends<AddressRegistered>()
          .Sends<UserRegistered>()
          .Sends<UserReleased>()
          .Sends<AddressReleased>(),
        cancellationToken)
      .ConfigureAwait(false);

  public async Task SendAsync(ISagaMessage message, CancellationToken cancellationToken)
  {
    var scope = _host.Services.CreateAsyncScope();
    await using (scope.ConfigureAwait(false))
    {
      await scope.ServiceProvider.GetRequiredService<IMessageSender>().SendAsync(message, cancellationToken)
        .ConfigureAwait(false);
    }
  }

  public async ValueTask DisposeAsync()
  {
    await _host.StopAsync(CancellationToken.None).ConfigureAwait(false);
    _host.Dispose();
  }
}
