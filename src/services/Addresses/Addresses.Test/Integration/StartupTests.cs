using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Serilog.Extensions.Logging;

namespace Addresses.Test.Integration;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public sealed class StartupTests
{
  [TestCase(null)]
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

  [Test]
  public void SendsItsLogsOnlyThroughSerilog()
  {
    using var factory = new AddressesApiFactory();

    Assert.That(
      factory.Services.GetServices<ILoggerProvider>(),
      Has.Exactly(1).Items.And.All.TypeOf<SerilogLoggerProvider>());
  }

  [TestCase("Addresses")]
  [TestCase("Microsoft.AspNetCore.Routing")]
  [TestCase("Microsoft.EntityFrameworkCore.Database.Command")]
  [TestCase("Yarp.ReverseProxy.Forwarder")]
  public void LogsEveryLevelInDevelopment(string category)
  {
    using var factory = new AddressesApiFactory();
    using var development = factory.WithWebHostBuilder(
      builder => builder.UseEnvironment(Environments.Development));
    var logger = development.Services.GetRequiredService<ILoggerFactory>().CreateLogger(category);

    Assert.That(logger.IsEnabled(LogLevel.Trace), Is.True);
  }

  [Test]
  public void RecordsEveryTraceInDevelopment()
  {
    using var factory = new AddressesApiFactory();
    using var development = factory.WithWebHostBuilder(
      builder => builder.UseEnvironment(Environments.Development));
    development.Services.GetRequiredService<TracerProvider>();
    var notSampledCaller = new ActivityContext(
      ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(), ActivityTraceFlags.None, isRemote: true);
    using var source = new ActivitySource("Wolverine");

    using var activity = source.StartActivity("test", ActivityKind.Server, notSampledCaller);

    Assert.That(activity?.Recorded, Is.True);
  }
}
