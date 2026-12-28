using System.Globalization;
using Microsoft.Extensions.Configuration;
using Saga.Resources;

namespace Saga.Messaging;

public sealed record MessagingSettings(
  MessagingProvider Provider, string QueuePrefix, AzureServiceBusSettings ServiceBus)
{
  public const string ProviderKey = "Messaging:Provider";
  public const string QueuePrefixKey = "Messaging:QueuePrefix";

  public static MessagingSettings Read(IConfiguration configuration)
  {
    var providerName = configuration[ProviderKey];
    if (!Enum.GetNames<MessagingProvider>().Contains(providerName, StringComparer.Ordinal))
    {
      throw new InvalidOperationException(GetMessage(SagaMessages.MessagingProviderInvalid));
    }

    var serviceBus = configuration.GetSection(AzureServiceBusSettings.SectionName).Get<AzureServiceBusSettings>();
    if (string.IsNullOrWhiteSpace(serviceBus?.ConnectionString))
    {
      throw new InvalidOperationException(GetMessage(SagaMessages.ServiceBusConnectionStringMissing));
    }

    return new MessagingSettings(
      Enum.Parse<MessagingProvider>(providerName!), configuration[QueuePrefixKey] ?? string.Empty, serviceBus);
  }

  private static string GetMessage(string key) =>
    SagaMessages.Resources.GetString(key, CultureInfo.CurrentUICulture)!;
}
