using System.Globalization;
using Commons.Messaging.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace Commons.Messaging;

/// <summary>
/// Atiende un mensaje en su propio ámbito de servicios y con el idioma de la petición que lo originó.
/// </summary>
public sealed class MessageDispatcher(IServiceScopeFactory scopes)
{
  public async Task DispatchAsync<TMessage>(TMessage message, CancellationToken cancellationToken)
    where TMessage : class, ISagaMessage
  {
    if (message is ILocalizedMessage { Language: { } language })
    {
      CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(language);
      CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture;
    }

    var scope = scopes.CreateAsyncScope();
    await using (scope.ConfigureAwait(false))
    {
      await scope.ServiceProvider.GetRequiredService<IMessageHandler<TMessage>>()
        .HandleAsync(message, cancellationToken)
        .ConfigureAwait(false);
    }
  }
}
