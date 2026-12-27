using Commons.Messaging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Company.Test.Integration;

/// <summary>
/// Wolverine tarda segundos en compilar cada manejador: si espera al primer mensaje, la primera alta vence.
/// </summary>
[TestFixture]
[Category("SC-006")]
public sealed class WarmUpTests
{
  [Test]
  public void EveryHandlerIsCompiledWhenTheServiceStarts()
  {
    using CapturingLoggerProvider logs = new();
    using var api = new CompanyApiFactory(CompanyApiFactory.Wolverine) { UsesRealOutbox = true };
    using var factory = api.WithWebHostBuilder(builder => builder.ConfigureLogging(logging =>
    {
      logging.AddFilter<CapturingLoggerProvider>(null, LogLevel.Debug);
      logging.AddProvider(logs);
    }));
    factory.CreateClient().Dispose();
    var messages = factory.Services.GetRequiredService<MessagingBuilder>().Handled;

    var pending = messages.Where(message =>
      !logs.Entries.Any(entry => entry.Contains($"Finished building the chain {message.Name}", StringComparison.Ordinal)));

    Assert.That(messages, Is.Not.Empty);
    Assert.That(pending, Is.Empty);
  }
}
