using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Serilog.Extensions.Logging;

namespace Identity.Test.Integration;

/// <summary>
/// Sus pruebas no usan datos: se ejecutan en paralelo.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public sealed class StartupTests
{
  [TestCase(null)]
  [TestCase("   ")]
  [Category("FR-024")]
  public void DoesNotStartWithoutAConnectionString(string? connectionString)
  {
    using var factory = new IdentityApiFactory(connectionString, IdentityApiFactory.TestSigningKey, "10");

    Assert.That(
      factory.CreateClient, Throws.InvalidOperationException.With.Message.Contains("ConnectionStrings:Identity"));
  }

  [TestCase(null)]
  [TestCase("bm8tZXMtYmFzZTY0")]
  [TestCase("no es base64")]
  [Category("FR-024")]
  public void DoesNotStartWithAnInvalidSigningKey(string? signingKey)
  {
    using var factory = new IdentityApiFactory(SqlServerFixture.ConnectionString, signingKey, "10");

    Assert.That(
      factory.CreateClient, Throws.TypeOf<OptionsValidationException>().With.Message.Contains("TokenSigningKey"));
  }

  [TestCase("0")]
  [TestCase("1441")]
  [TestCase("abc")]
  [Category("FR-007")]
  public void DoesNotStartWithAnInvalidTokenTimeOut(string tokenTimeOut)
  {
    using var factory = new IdentityApiFactory(
      SqlServerFixture.ConnectionString, IdentityApiFactory.TestSigningKey, tokenTimeOut);

    Assert.That(factory.CreateClient, Throws.Exception.With.Message.Contains("TokenTimeOut"));
  }

  [Test]
  [Category("FR-026")]
  public void RegistersTelemetry()
  {
    using var factory = new IdentityApiFactory();

    Assert.That(factory.Services.GetService<TracerProvider>(), Is.Not.Null);
    Assert.That(factory.Services.GetService<MeterProvider>(), Is.Not.Null);
  }

  [Test]
  public void SendsItsLogsOnlyThroughSerilog()
  {
    using var factory = new IdentityApiFactory();

    Assert.That(
      factory.Services.GetServices<ILoggerProvider>(),
      Has.Exactly(1).Items.And.All.TypeOf<SerilogLoggerProvider>());
  }

  [TestCase("Identity")]
  [TestCase("Microsoft.AspNetCore.Routing")]
  [TestCase("Microsoft.EntityFrameworkCore.Database.Command")]
  [TestCase("Yarp.ReverseProxy.Forwarder")]
  public void LogsEveryLevelInDevelopment(string category)
  {
    using var factory = new IdentityApiFactory();
    using var development = factory.WithWebHostBuilder(
      builder => builder.UseEnvironment(Environments.Development));
    var logger = development.Services.GetRequiredService<ILoggerFactory>().CreateLogger(category);

    Assert.That(logger.IsEnabled(LogLevel.Trace), Is.True);
  }

  [Test]
  public void RecordsEveryTraceInDevelopment()
  {
    using var factory = new IdentityApiFactory();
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
