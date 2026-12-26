using Commons.Messaging;

namespace Company.Test.Integration.Broker;

internal sealed record BrokerSettings(string QueuePrefix, AzureServiceBusSettings ServiceBus)
{
  public Dictionary<string, string?> ToConfiguration(string provider) => new()
  {
    [MessagingSettings.ProviderKey] = provider,
    [MessagingSettings.QueuePrefixKey] = QueuePrefix,
    [$"{AzureServiceBusSettings.SectionName}:{nameof(AzureServiceBusSettings.ConnectionString)}"] =
      ServiceBus.ConnectionString,
    [$"{AzureServiceBusSettings.SectionName}:{nameof(AzureServiceBusSettings.AdministrationConnectionString)}"] =
      ServiceBus.AdministrationConnectionString
  };
}
