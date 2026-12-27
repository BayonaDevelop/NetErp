using System.Net;
using Commons.Messaging.Contracts;
using Company.Application.Contracts;
using Company.Application.Registration.Saga;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Company.Test.Integration;

/// <summary>
/// Usa el outbox real de cada librería, para incluir lo que ellas mismas registran.
/// </summary>
[TestFixture(CompanyApiFactory.Wolverine)]
[TestFixture(CompanyApiFactory.MassTransit)]
[Category("FR-021")]
public sealed class SensitiveDataTests(string provider)
{
  private static readonly string[] PersonalData =
  [
    TestData.Password,
    FakeBus.PasswordHash,
    TestData.Email,
    TestData.IndividualRfc,
    TestData.Curp,
    TestData.StreetName,
    TestData.SettlementName
  ];

  private CapturingLoggerProvider _logs = null!;
  private TelemetryReader _telemetry = null!;
  private CompanyApiFactory _api = null!;
  private WebApplicationFactory<Program> _factory = null!;
  private HttpClient _client = null!;

  [SetUp]
  public async Task StartApiAsync()
  {
    await TestData.ResetAsync(CancellationToken.None).ConfigureAwait(false);
    _logs = new CapturingLoggerProvider();
    _telemetry = new TelemetryReader();
    _api = new CompanyApiFactory(provider) { UsesRealOutbox = true };
    _factory = _api.WithWebHostBuilder(builder => builder.ConfigureLogging(logging =>
    {
      logging.SetMinimumLevel(LogLevel.Trace);
      logging.AddProvider(_logs);
    }));
    _client = _factory.CreateClient();
    Bus.Reset();
  }

  [TearDown]
  public void StopApi()
  {
    _client.Dispose();
    _factory.Dispose();
    _api.Dispose();
    _telemetry.Dispose();
    _logs.Dispose();
  }

  private FakeBus Bus => _factory.Services.GetRequiredService<FakeBus>();

  [Test]
  public async Task ACompletedRegistrationLeavesNoPersonalDataAsync()
  {
    var registration = RegisterAsync();
    var sagaId = await WaitForAddressOrderAsync().ConfigureAwait(false);
    await AnswerAddressAsync(sagaId).ConfigureAwait(false);
    await Bus.AnswerAsync(
        new UserRegistered(sagaId, MessageOutcome.Succeeded, [], FakeBus.UserId), CancellationToken.None)
      .ConfigureAwait(false);

    var response = await registration.ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created), response.Body.ToString());
    AssertNoPersonalData();
  }

  [Test]
  public async Task ARepeatedRfcLeavesNoPersonalDataAsync()
  {
    var registration = RegisterAsync();
    var sagaId = await WaitForAddressOrderAsync().ConfigureAwait(false);
    var context = SqlServerFixture.CreateContext();
    await using (context.ConfigureAwait(false))
    {
      context.Companies.Add(new() { Rfc = TestData.IndividualRfc, LegalName = TestData.LegalName });
      await context.SaveChangesAsync(CancellationToken.None).ConfigureAwait(false);
    }

    await AnswerAddressAsync(sagaId).ConfigureAwait(false);

    var response = await registration.ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest), response.Body.ToString());
    AssertNoPersonalData();
  }

  private void AssertNoPersonalData()
  {
    Assert.That(_logs.Entries, Is.Not.Empty);
    Assert.That(_telemetry.Entries, Is.Not.Empty);
    var leaks = _logs.Entries.Concat(_telemetry.Entries)
      .Where(entry => PersonalData.Any(value => entry.Contains(value, StringComparison.OrdinalIgnoreCase)));
    Assert.That(leaks, Is.Empty);
  }

  private async Task<ApiResponse> RegisterAsync()
  {
    var company = TestData.NewCompany(TestData.IndividualRfc);
    company["curp"] = TestData.Curp;
    company["tax_regime"] = "612";
    return await ApiTestBase.SendAsync(_client, HttpMethod.Post, string.Empty, company, CancellationToken.None)
      .ConfigureAwait(false);
  }

  private async Task AnswerAddressAsync(Guid sagaId) =>
    await Bus.AnswerAsync(
        new AddressRegistered(sagaId, MessageOutcome.Succeeded, [], FakeBus.AddressId), CancellationToken.None)
      .ConfigureAwait(false);

  private static async Task<Guid> WaitForAddressOrderAsync()
  {
    using CancellationTokenSource limit = new(TimeSpan.FromSeconds(10));
    while (true)
    {
      var sagas = await TestData.ListSagasAsync(CancellationToken.None).ConfigureAwait(false);
      if (sagas.SingleOrDefault() is { Step: RegistrationStep.RegisteringAddress } saga)
      {
        return saga.Id;
      }

      await Task.Delay(TimeSpan.FromMilliseconds(20), limit.Token).ConfigureAwait(false);
    }
  }
}
