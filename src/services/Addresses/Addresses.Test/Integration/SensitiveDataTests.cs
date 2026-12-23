using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace Addresses.Test.Integration;

[TestFixture]
[Category("FR-028")]
public sealed class SensitiveDataTests : CreateAddressTestBase
{
  [Test]
  public async Task TelemetryContainsNoAddressDataAsync()
  {
    var logs = new CapturingLoggerProvider();
    ConcurrentQueue<string> tags = new();
    using var listener = CreateListener(tags);
    ActivitySource.AddActivityListener(listener);
    using var factory = Factory.WithWebHostBuilder(builder => builder.ConfigureLogging(logging =>
    {
      logging.SetMinimumLevel(LogLevel.Trace);
      logging.AddProvider(logs);
    }));
    using var client = factory.CreateClient();
    string[] secrets = ["Calle Secreta", "Colonia Secreta", "Porton Secreto", "INT-7731", "EXT-7732", "CP-7733"];
    var body = AddressBody(StreetBody(secrets[0], secrets[1]), secrets[5]);
    body["indications"] = secrets[2];
    body["internal_number"] = secrets[3];
    body["external_number"] = secrets[4];

    var created = await SendAsync(
        client, HttpMethod.Post, string.Empty, JsonSerializer.Serialize(body), null, null, CancellationToken.None)
      .ConfigureAwait(false);
    var loaded = await SendAsync(
        client, HttpMethod.Get, $"/{created.Number("id")}", null, null, null, CancellationToken.None)
      .ConfigureAwait(false);

    var telemetry = string.Join('\n', logs.Entries.Concat(tags));
    Assert.That(created.Status, Is.EqualTo(HttpStatusCode.Created));
    Assert.That(loaded.Status, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(logs.Entries, Is.Not.Empty);
    Assert.That(tags, Is.Not.Empty);
    Assert.That(secrets.Where(telemetry.Contains), Is.Empty);
  }

  private static ActivityListener CreateListener(ConcurrentQueue<string> tags) => new()
  {
    ShouldListenTo = _ => true,
    Sample = (ref _) => ActivitySamplingResult.AllDataAndRecorded,
    ActivityStopped = activity =>
    {
      foreach (var tag in activity.TagObjects)
      {
        tags.Enqueue($"{tag.Key}={tag.Value}");
      }
    }
  };
}
