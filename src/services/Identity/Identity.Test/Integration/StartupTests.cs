using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Identity.Test.Integration;

/// <summary>
/// Sus pruebas no usan datos y se ejecutan en paralelo: cada arranque fallido tarda varios segundos en cerrarse.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public sealed class StartupTests
{
  [TestCase(null)]
  [TestCase("")]
  [TestCase("   ")]
  [Category("FR-024")]
  public void DoesNotStartWithoutAConnectionString(string? connectionString)
  {
    using var factory = new IdentityApiFactory(connectionString, IdentityApiFactory.TestSigningKey, "10");

    Assert.That(
      factory.CreateClient, Throws.InvalidOperationException.With.Message.Contains("ConnectionStrings:Identity"));
  }

  [TestCase(null)]
  [TestCase("")]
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
  [TestCase("-5")]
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
}
