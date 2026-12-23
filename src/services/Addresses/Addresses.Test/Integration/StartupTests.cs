using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Addresses.Test.Integration;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public sealed class StartupTests
{
  [TestCase(null)]
  [TestCase("")]
  [TestCase("   ")]
  [Category("FR-026")]
  public void DoesNotStartWithoutAConnectionString(string? connectionString)
  {
    using var factory = new AddressesApiFactory(connectionString);

    Assert.That(
      factory.CreateClient, Throws.InvalidOperationException.With.Message.Contains("ConnectionStrings:Addresses"));
  }

  [Test]
  [Category("FR-028")]
  public void RegistersTelemetry()
  {
    using var factory = new AddressesApiFactory();

    Assert.That(factory.Services.GetService<TracerProvider>(), Is.Not.Null);
    Assert.That(factory.Services.GetService<MeterProvider>(), Is.Not.Null);
  }
}
