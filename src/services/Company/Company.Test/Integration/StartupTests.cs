using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Serilog.Extensions.Logging;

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

  [Test]
  public void SendsItsLogsOnlyThroughSerilog()
  {
    using var factory = new CompanyApiFactory();

    Assert.That(
      factory.Services.GetServices<ILoggerProvider>(),
      Has.Exactly(1).Items.And.All.TypeOf<SerilogLoggerProvider>());
  }

  [TestCase("Company")]
  [TestCase("Microsoft.AspNetCore.Routing")]
  [TestCase("Microsoft.EntityFrameworkCore.Database.Command")]
  [TestCase("Yarp.ReverseProxy.Forwarder")]
  public void LogsEveryLevelInDevelopment(string category)
  {
    using var factory = new CompanyApiFactory();
    using var development = factory.WithWebHostBuilder(
      builder => builder.UseEnvironment(Environments.Development));
    var logger = development.Services.GetRequiredService<ILoggerFactory>().CreateLogger(category);

    Assert.That(logger.IsEnabled(LogLevel.Trace), Is.True);
  }

  [Test]
  public void RecordsEveryTraceInDevelopment()
  {
    using var factory = new CompanyApiFactory();
    using var development = factory.WithWebHostBuilder(
      builder => builder.UseEnvironment(Environments.Development));
    development.Services.GetRequiredService<TracerProvider>();
    var notSampledCaller = new ActivityContext(
      ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(), ActivityTraceFlags.None, isRemote: true);
    using var source = new ActivitySource("Wolverine");

    using var activity = source.StartActivity("test", ActivityKind.Server, notSampledCaller);

    Assert.That(activity?.Recorded, Is.True);
  }

  private static void AssertDoesNotStart(CompanyApiFactory factory, string setting)
  {
    using (factory)
    {
      Assert.That(factory.CreateClient, Throws.InvalidOperationException.With.Message.Contains(setting));
    }
  }
}
