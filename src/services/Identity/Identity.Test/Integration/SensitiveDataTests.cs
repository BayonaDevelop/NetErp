using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Identity.Test.Integration;

[TestFixture]
public sealed class SensitiveDataTests : ApiTestBase
{
  [Test]
  [Category("FR-026")]
  public async Task TelemetryContainsNoPasswordsTokensOrEmailsAsync()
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

    await SendAsync(client, "/users", TestData.NewUser(), HttpStatusCode.Created).ConfigureAwait(false);
    var tokens = await SendAsync(client, "/login", TestData.Credentials(), HttpStatusCode.OK).ConfigureAwait(false);
    var refreshed = await SendAsync(
        client, "/refresh-token", TestData.RefreshRequest(tokens.Text("refresh_token")), HttpStatusCode.OK)
      .ConfigureAwait(false);
    Clock.Advance(TimeSpan.FromSeconds(1));
    var wrongCredentials = TestData.Credentials(password: TestData.WrongPassword);
    for (var failure = 0; failure < 3; failure++)
    {
      await SendAsync(client, "/login", wrongCredentials, HttpStatusCode.Unauthorized).ConfigureAwait(false);
    }

    await SendAsync(client, "/login", wrongCredentials, HttpStatusCode.TooManyRequests).ConfigureAwait(false);

    string[] secrets =
    [
      TestData.Password,
      TestData.WrongPassword,
      TestData.Email,
      tokens.Text("access_token"),
      tokens.Text("refresh_token"),
      refreshed.Text("access_token"),
      refreshed.Text("refresh_token")
    ];
    var telemetry = string.Join('\n', logs.Entries.Concat(tags));
    Assert.That(logs.Entries, Is.Not.Empty);
    Assert.That(tags, Is.Not.Empty);
    Assert.That(secrets.Where(telemetry.Contains), Is.Empty);
  }

  [Test]
  [Category("SC-006")]
  public async Task ResponsesContainNoPasswordsHashesOrTokensAsync()
  {
    var created = await PostAsync("/users", TestData.NewUser(), CancellationToken.None).ConfigureAwait(false);
    var tokens = await LoginAsync(CancellationToken.None).ConfigureAwait(false);
    var userId = created.Body.GetProperty("id").GetGuid();
    List<ApiResponse> responses = [created];
    foreach (var path in (string[])[$"/users?company_id={TestData.CompanyId}", $"/users/{userId}", "/roles"])
    {
      var response = await GetAsync(path, CancellationToken.None, tokens.AccessToken).ConfigureAwait(false);
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      responses.Add(response);
    }

    string[] secrets =
    [
      TestData.Password,
      await ReadPasswordHashAsync().ConfigureAwait(false),
      tokens.AccessToken,
      tokens.RefreshToken
    ];
    var bodies = string.Join('\n', responses.Select(response => response.Body.GetRawText()));
    Assert.That(secrets.Where(bodies.Contains), Is.Empty);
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

  private static async Task<ApiResponse> SendAsync(
    HttpClient client, string path, object body, HttpStatusCode expected)
  {
    var response = await SendAsync(
        client, HttpMethod.Post, path, JsonSerializer.Serialize(body), CancellationToken.None)
      .ConfigureAwait(false);
    Assert.That(response.Status, Is.EqualTo(expected));
    return response;
  }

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
