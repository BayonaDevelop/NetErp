using System.Resources;

namespace Saga.Resources;

public static class SagaMessages
{
  public const string MessagingProviderInvalid = nameof(MessagingProviderInvalid);
  public const string ServiceBusConnectionStringMissing = nameof(ServiceBusConnectionStringMissing);

  public static ResourceManager Resources { get; } =
    new(typeof(SagaMessages).FullName!, typeof(SagaMessages).Assembly);
}
