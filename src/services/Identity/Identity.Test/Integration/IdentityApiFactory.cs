using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Test.Integration;

public sealed class IdentityApiFactory(string? connectionString, string? signingKey, string? tokenTimeOut)
  : WebApplicationFactory<Program>
{
  public const string UnreachableConnectionString =
    "Data Source=127.0.0.1,1;Initial Catalog=none;User ID=none;Password=none;Connect Timeout=1;Encrypt=False";

  public static readonly string TestSigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

  /// <summary>
  /// En las pruebas no hay colector de telemetría: sin este límite, cada Api tarda unos 8 segundos en cerrarse.
  /// </summary>
  private const string TelemetryTimeoutInMilliseconds = "1";

  public IdentityApiFactory() : this(SqlServerFixture.ConnectionString, TestSigningKey, "10")
  {
  }

  public IdentityApiFactory(int tokenTimeOut)
    : this(SqlServerFixture.ConnectionString, TestSigningKey, tokenTimeOut.ToString(CultureInfo.InvariantCulture))
  {
  }

  public MutableTimeProvider Clock { get; } = new();

  protected override void ConfigureWebHost(IWebHostBuilder builder)
  {
    builder.UseEnvironment("Testing");
    builder.UseSetting("OTEL_EXPORTER_OTLP_TIMEOUT", TelemetryTimeoutInMilliseconds);
    UseOptionalSetting(builder, "ConnectionStrings:Identity", connectionString);
    UseOptionalSetting(builder, "TokenSigningKey", signingKey);
    UseOptionalSetting(builder, "TokenTimeOut", tokenTimeOut);
    builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Clock));
  }

  private static void UseOptionalSetting(IWebHostBuilder builder, string key, string? value)
  {
    if (value is not null)
    {
      builder.UseSetting(key, value);
    }
  }
}
