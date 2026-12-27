using System.Globalization;
using Commons.I18n;
using Microsoft.Extensions.Configuration;

namespace Commons.Messaging;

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
      throw new InvalidOperationException(GetMessage(CommonMessages.MessagingProviderInvalid));
    }

    var serviceBus = configuration.GetSection(AzureServiceBusSettings.SectionName).Get<AzureServiceBusSettings>();
    if (string.IsNullOrWhiteSpace(serviceBus?.ConnectionString))
    {
      throw new InvalidOperationException(GetMessage(CommonMessages.ServiceBusConnectionStringMissing));
    }

    return new MessagingSettings(
      Enum.Parse<MessagingProvider>(providerName!), configuration[QueuePrefixKey] ?? string.Empty, serviceBus);
  }

  private static string GetMessage(string key) =>
    CommonMessages.Resources.GetString(key, CultureInfo.CurrentUICulture)!;
}
