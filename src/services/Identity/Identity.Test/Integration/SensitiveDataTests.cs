using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Identity.Test.Integration;

[TestFixture]
public sealed class SensitiveDataTests
{
  private const string WrongPassword = "Equivocada1";

  [SetUp]
  public async Task ResetDataAsync() => await TestData.ResetAsync(CancellationToken.None).ConfigureAwait(false);

  [Test]
  public async Task TelemetryContainsNoPasswordsTokensOrEmailsAsync()
  {
    var logs = new CapturingLoggerProvider();
    ConcurrentQueue<string> tags = new();
    using var listener = new ActivityListener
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
    ActivitySource.AddActivityListener(listener);
    using var baseFactory = new IdentityApiFactory();
    using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureLogging(logging =>
    {
      logging.SetMinimumLevel(LogLevel.Trace);
      logging.AddProvider(logs);
    }));
    using var client = factory.CreateClient();

    var created = await PostAsync(client, "/users", TestData.NewUser()).ConfigureAwait(false);
    var tokens = await PostAsync(client, "/login", TestData.Credentials()).ConfigureAwait(false);
    for (var attempt = 0; attempt < 4; attempt++)
    {
      await PostAsync(client, "/login", TestData.Credentials(password: WrongPassword)).ConfigureAwait(false);
    }

    var refreshed = await PostAsync(
        client, "/refresh-token", new Dictionary<string, string> { ["refresh_token"] = tokens.Text("refresh_token") })
      .ConfigureAwait(false);

    Assert.That(created.Status, Is.EqualTo(HttpStatusCode.Created));
    Assert.That(refreshed.Status, Is.EqualTo(HttpStatusCode.OK));
    string[] secrets =
    [
      TestData.Password,
      WrongPassword,
      TestData.Email,
      tokens.Text("access_token"),
      tokens.Text("refresh_token"),
      refreshed.Text("access_token"),
      refreshed.Text("refresh_token")
    ];
    var telemetry = string.Join('\n', logs.Entries.Concat(tags));
    Assert.That(logs.Entries, Is.Not.Empty);
    Assert.Multiple(() =>
    {
      foreach (var secret in secrets)
      {
        Assert.That(telemetry, Does.Not.Contain(secret));
      }
    });
  }

  [Test]
  public async Task QueryResponsesContainNoPasswordsHashesOrTokensAsync()
  {
    using var factory = new IdentityApiFactory();
    using var client = factory.CreateClient();
    var created = await PostAsync(client, "/users", TestData.NewUser()).ConfigureAwait(false);
    var tokens = await PostAsync(client, "/login", TestData.Credentials()).ConfigureAwait(false);
    var accessToken = tokens.Text("access_token");
    var hash = await ReadPasswordHashAsync().ConfigureAwait(false);

    ApiResponse[] responses =
    [
      created,
      await ApiTestBase.SendAsync(client, HttpMethod.Get, $"/users?company_id={TestData.CompanyId}", null, CancellationToken.None, accessToken).ConfigureAwait(false),
      await ApiTestBase.SendAsync(client, HttpMethod.Get, $"/users/{created.Body.GetProperty("id").GetInt32()}", null, CancellationToken.None, accessToken).ConfigureAwait(false),
      await ApiTestBase.SendAsync(client, HttpMethod.Get, "/roles", null, CancellationToken.None, accessToken).ConfigureAwait(false)
    ];

    Assert.Multiple(() =>
    {
      foreach (var response in responses)
      {
        var body = response.Body.GetRawText();
        Assert.That(body, Does.Not.Contain(TestData.Password));
        Assert.That(body, Does.Not.Contain(hash));
        Assert.That(body, Does.Not.Contain(accessToken));
        Assert.That(body, Does.Not.Contain(tokens.Text("refresh_token")));
      }
    });
  }

  private static async Task<ApiResponse> PostAsync(HttpClient client, string path, object body) =>
    await ApiTestBase.SendAsync(client, HttpMethod.Post, path, JsonSerializer.Serialize(body), CancellationToken.None)
      .ConfigureAwait(false);

  private static async Task<string> ReadPasswordHashAsync()
  {
    var context = SqlServerFixture.CreateContext();
    await using (context.ConfigureAwait(false))
    {
      return await context.Users.Select(user => user.PasswordHash).SingleAsync(CancellationToken.None)
        .ConfigureAwait(false);
    }
  }
}
