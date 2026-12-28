using System.Net;
using Company.Application.Contracts;
using Company.Application.Saga;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Saga.Orchestration;

namespace Company.Test.Integration;

[TestFixture]
[Category("HU4")]
public sealed class SagaRecoveryTests : ApiTestBase
{
  [Test]
  public async Task ResendsAnUnansweredStepAndThenRevertsItAsync()
  {
    Bus.Silence<RegisterUser>();
    var response = await RegisterAsync(TestData.NewCompany(), CancellationToken.None).ConfigureAwait(false);
    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.ServiceUnavailable));

    await RecoverAfterAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
    Assert.That(Bus.Sent.OfType<RegisterUser>().Count(), Is.EqualTo(1), "todavía no toca reenviar");

    await RecoverAfterAsync(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
    Assert.That(Bus.Sent.OfType<RegisterUser>().Count(), Is.EqualTo(2));

    await RecoverAfterAsync(TimeSpan.FromSeconds(7)).ConfigureAwait(false);

    var sagas = await TestData.ListSagasAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(sagas.Single().Status, Is.EqualTo(SagaStatus.Failed));
    await AssertNothingWasSavedAsync().ConfigureAwait(false);
  }

  [Test]
  public async Task AnAbandonedValidationFailsAsync()
  {
    Bus.Silence<ValidateUser>();
    await RegisterAsync(TestData.NewCompany(), CancellationToken.None).ConfigureAwait(false);

    await RecoverAfterAsync(CompanyRegistrationSaga.StepTimeout).ConfigureAwait(false);

    var sagas = await TestData.ListSagasAsync(CancellationToken.None).ConfigureAwait(false);
    Assert.That(sagas.Single().Status, Is.EqualTo(SagaStatus.Failed));
    Assert.That(TestData.DataProperties(sagas.Single()), Is.Empty);
  }

  [Test]
  [Category("FR-012")]
  public async Task AlertsFromTheFifthAttemptWithoutPersonalDataAsync()
  {
    Bus.Silence<RegisterUser>();
    Bus.Silence<ReleaseAddress>();
    await RegisterAsync(TestData.NewCompany(), CancellationToken.None).ConfigureAwait(false);
    await RecoverAfterAsync(CompanyRegistrationSaga.StepTimeout).ConfigureAwait(false);
    var companyId = Bus.Sent.OfType<RegisterUser>().First().CompanyId;

    for (var attempt = 1; attempt <= 4; attempt++)
    {
      Assert.That(await RecoverAfterAsync(CompanyRegistrationSaga.MaximumReleaseInterval).ConfigureAwait(false), Is.Empty);
    }

    var alerts = await RecoverAfterAsync(CompanyRegistrationSaga.MaximumReleaseInterval).ConfigureAwait(false);

    Assert.That(alerts, Has.Count.EqualTo(1));
    Assert.That(alerts.Single(), Does.Contain($"CompanyId={companyId}").And.Contain($"AddressId={FakeBus.AddressId}"));
    string[] personalData = [TestData.Email, TestData.LegalEntityRfc, TestData.StreetName, TestData.LegalName];
    Assert.That(personalData.Where(alerts.Single().Contains), Is.Empty);
  }

  /// <summary>
  /// Adelanta el reloj, revisa las sagas y devuelve los registros de error que escribió la revisión.
  /// </summary>
  private async Task<IReadOnlyCollection<string>> RecoverAfterAsync(TimeSpan interval)
  {
    Clock.Advance(interval);
    using var logs = new CapturingLoggerProvider();
    using var loggers = LoggerFactory.Create(logging => logging.AddProvider(logs).SetMinimumLevel(LogLevel.Error));
    var scope = Factory.Services.CreateAsyncScope();
    await using (scope.ConfigureAwait(false))
    {
      var recovery = ActivatorUtilities.CreateInstance<SagaRecovery<CompanyRegistrationSaga>>(
        scope.ServiceProvider, loggers.CreateLogger<SagaRecovery<CompanyRegistrationSaga>>());
      await recovery.RunAsync(CancellationToken.None).ConfigureAwait(false);
    }

    return logs.Entries;
  }
}
