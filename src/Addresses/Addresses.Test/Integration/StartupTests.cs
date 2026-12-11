using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Addresses.Test.Integration;

[TestFixture]
public sealed class StartupTests
{
  [TestCase(null)]
  [TestCase("")]
  [TestCase("   ")]
  public void ApiDoesNotStartWithoutConnectionString(string? connectionString)
  {
    using var factory = new AddressesApiFactory(connectionString);

    var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

    Assert.That(exception!.Message, Does.Contain("ConnectionStrings:Addresses"));
  }

  [Test]
  public async Task ApiPublishesItsOpenApiDocumentAsync()
  {
    using var factory = new AddressesApiFactory();
    using var client = factory.CreateClient();

    var json = await client.GetStringAsync("/openapi/v1.json", CancellationToken.None).ConfigureAwait(false);

    using var document = JsonDocument.Parse(json);
    Assert.That(document.RootElement.GetProperty("servers")[0].GetProperty("url").GetString(), Is.EqualTo("/"));
  }

  [Test]
  public void ApiRegistersTelemetry()
  {
    using var factory = new AddressesApiFactory();

    Assert.Multiple(() =>
    {
      Assert.That(factory.Services.GetService<TracerProvider>(), Is.Not.Null);
      Assert.That(factory.Services.GetService<MeterProvider>(), Is.Not.Null);
    });
  }
}
