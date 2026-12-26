using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Company.Test.Integration;

[TestFixture]
[Category("FR-019")]
public sealed class StartupTests
{
  [TestCase(null)]
  [TestCase("   ")]
  public void DoesNotStartWithoutAConnectionString(string? connectionString) =>
    AssertDoesNotStart(
      new CompanyApiFactory(connectionString, CompanyApiFactory.Wolverine, CompanyApiFactory.BusConnectionString),
      "ConnectionStrings:Company");

  [TestCase(null)]
  [TestCase("   ")]
  public void DoesNotStartWithoutABusConnectionString(string? busConnectionString) =>
    AssertDoesNotStart(
      new CompanyApiFactory(SqlServerFixture.ConnectionString, CompanyApiFactory.MassTransit, busConnectionString),
      "AzureServiceBus:ConnectionString");

  [TestCase(null)]
  [TestCase("")]
  [TestCase("RabbitMQ")]
  [TestCase("wolverine")]
  [TestCase("0")]
  public void DoesNotStartWithAnUnknownProvider(string? provider) =>
    AssertDoesNotStart(
      new CompanyApiFactory(SqlServerFixture.ConnectionString, provider, CompanyApiFactory.BusConnectionString),
      "Messaging:Provider");

  [TestCase(CompanyApiFactory.Wolverine)]
  [TestCase(CompanyApiFactory.MassTransit)]
  [Category("FR-021")]
  public void StartsWithEachProviderAndRegistersTelemetry(string provider)
  {
    using var factory = new CompanyApiFactory(provider);

    Assert.That(factory.Services.GetService<TracerProvider>(), Is.Not.Null);
    Assert.That(factory.Services.GetService<MeterProvider>(), Is.Not.Null);
  }

  private static void AssertDoesNotStart(CompanyApiFactory factory, string setting)
  {
    using (factory)
    {
      Assert.That(factory.CreateClient, Throws.InvalidOperationException.With.Message.Contains(setting));
    }
  }
}
