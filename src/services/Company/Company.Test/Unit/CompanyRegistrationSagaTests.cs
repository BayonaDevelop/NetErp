using Commons.Messaging.Contracts;
using Commons.Messaging.Sagas;
using Company.Application.Contracts;
using Company.Application.Registration.Saga;

namespace Company.Test.Unit;

[TestFixture]
public sealed class CompanyRegistrationSagaTests
{
  private const string Hash = "hash";
  private const int RoleId = 3;
  private const long AddressId = 7;
  private const long CompanyId = 12;

  private static readonly DateTime Start = new(2026, 12, 25, 12, 0, 0, DateTimeKind.Utc);
  private static readonly Guid UserId = Guid.CreateVersion7();
  private static readonly MessageErrorDTO Error = new("Email", "mensaje");

  private static readonly CompanyData Company = new("ABC010203AB1", null, "ABC", null, "601");
  private static readonly AddressDataDTO Address = new("44160", null, null, null, null, null, null);

  [Test]
  [Category("HU2")]
  public void BeginsValidatingTheUserWithoutPendingMessages()
  {
    var saga = CompanyRegistrationSaga.Begin("es-MX", " ana@empresa.mx ", Start);

    AssertState(saga, RegistrationStep.ValidatingUser, SagaStatus.Running);
    Assert.Multiple(() =>
    {
      Assert.That(saga.Messages, Is.Empty);
      Assert.That(saga.Data.Email, Is.EqualTo("ana@empresa.mx"));
      Assert.That(saga.Instance.NextAttemptAt, Is.EqualTo(Start + CompanyRegistrationSaga.StepTimeout));
    });
  }

  [Test]
  [Category("HU2")]
  public void AValidUserWaitsForTheRequestAndThenRegistersTheAddress()
  {
    var saga = CompanyRegistrationSaga.Begin("en-US", "ana@empresa.mx", Start);

    Assert.That(saga.Start(Company, Address, Start), Is.False, "sin respuesta de Identity");
    Assert.That(saga.UserValidated(ValidUser(saga), Start), Is.True);
    AssertState(saga, RegistrationStep.ValidatingUser, SagaStatus.Running);
    Assert.That(saga.UserValidated(ValidUser(saga), Start), Is.False, "respuesta repetida");
    Assert.That(saga.Start(Company, Address, Start), Is.True);

    AssertState(saga, RegistrationStep.RegisteringAddress, SagaStatus.Running);
    Assert.That(saga.Messages, Is.EqualTo([new RegisterAddress(saga.Id, "en-US", Address)]));
  }

  [TestCase(MessageOutcome.Rejected, SagaFailureReason.Rejected)]
  [TestCase(MessageOutcome.Unavailable, SagaFailureReason.Unavailable)]
  [TestCase(MessageOutcome.Failed, SagaFailureReason.Inconsistent)]
  [Category("HU2")]
  public void AnInvalidUserEndsTheSagaWithNothingToRevert(MessageOutcome outcome, SagaFailureReason reason)
  {
    var saga = CompanyRegistrationSaga.Begin("es-MX", "ana@empresa.mx", Start);

    saga.UserValidated(new UserValidated(saga.Id, outcome, [Error], null, null), Start);

    AssertState(saga, RegistrationStep.Failed, SagaStatus.Failed);
    Assert.Multiple(() =>
    {
      Assert.That(saga.Failure!.Reason, Is.EqualTo(reason));
      Assert.That(
        saga.Failure.Errors.Select(error => error.Field),
        Is.EqualTo(outcome == MessageOutcome.Rejected ? ["User.Email"] : Array.Empty<string>()));
      Assert.That(saga.Messages, Is.Empty);
      Assert.That(saga.Instance.NextAttemptAt, Is.Null);
      Assert.That(saga.Data, Is.EqualTo(new CompanyRegistrationData()));
    });
  }

  [Test]
  [Category("HU2")]
  public void DiscardsAnswersOfOtherSteps()
  {
    var saga = CompanyRegistrationSaga.Begin("es-MX", "ana@empresa.mx", Start);

    Assert.Multiple(() =>
    {
      Assert.That(saga.AddressRegistered(ValidAddress(saga), Start), Is.False);
      Assert.That(saga.UserRegistered(CreatedUser(saga), Start), Is.False);
      Assert.That(saga.UserReleased(Start), Is.False);
      Assert.That(saga.AddressReleased(Start), Is.False);
      Assert.That(saga.CompanyRejected(Error, Start), Is.False);
    });
    AssertState(saga, RegistrationStep.ValidatingUser, SagaStatus.Running);
  }

  [Test]
  [Category("HU3")]
  public void ARegisteredAddressSavesTheCompanyAndThenRegistersTheUser()
  {
    var saga = AtRegisteringAddress();

    Assert.That(saga.AddressRegistered(ValidAddress(saga), Start), Is.True);

    AssertState(saga, RegistrationStep.RegisteringUser, SagaStatus.Running);
    Assert.That(saga.Messages, Is.Empty, "la empresa todavía no tiene identificador");
    Assert.That(saga.CompanyToSave!.AddressId, Is.EqualTo(AddressId));

    saga.CompanySaved(CompanyId);

    Assert.That(
      saga.Messages, Is.EqualTo([new RegisterUser(saga.Id, "es-MX", CompanyId, "ana@empresa.mx", Hash, RoleId)]));
    Assert.That(saga.CompanyToSave, Is.Null);
  }

  [Test]
  [Category("HU3")]
  public void ARejectedAddressIsReleasedWithoutACompany()
  {
    var saga = AtRegisteringAddress();

    saga.AddressRegistered(
      new AddressRegistered(saga.Id, MessageOutcome.Rejected, [new("Street.LocalityId", "mensaje")], null), Start);

    AssertState(saga, RegistrationStep.Releasing, SagaStatus.Compensating);
    AssertReleases(saga, companyId: null);
    Assert.That(saga.Failure!.Errors.Single().Field, Is.EqualTo("Address.Street.LocalityId"));
    Assert.That(saga.CompanyToDelete, Is.Null);
  }

  [Test]
  [Category("HU4")]
  public void ARepeatedCompanyReleasesTheAddress()
  {
    var saga = AtRegisteringAddress();

    saga.CompanyRejected(new MessageErrorDTO("Rfc", "ya existe"), Start);

    AssertState(saga, RegistrationStep.Releasing, SagaStatus.Compensating);
    AssertReleases(saga, companyId: null);
    Assert.That(saga.Failure!.Errors.Single().Field, Is.EqualTo("Rfc"));
  }

  [Test]
  [Category("HU5")]
  public void ACreatedUserCompletesTheSagaAndKeepsOnlyIdentifiers()
  {
    var saga = AtRegisteringUser();

    saga.UserRegistered(CreatedUser(saga), Start);

    AssertState(saga, RegistrationStep.Completed, SagaStatus.Completed);
    Assert.That(
      saga.Data,
      Is.EqualTo(new CompanyRegistrationData { AddressId = AddressId, CompanyId = CompanyId, UserId = UserId }));
    Assert.That(saga.UserRegistered(CreatedUser(saga), Start), Is.False, "respuesta repetida");
  }

  [Test]
  [Category("HU5")]
  public void ARejectedUserDeletesTheCompanyAndReleasesTheRest()
  {
    var saga = AtRegisteringUser();

    saga.UserRegistered(new UserRegistered(saga.Id, MessageOutcome.Rejected, [Error], null), Start);

    AssertState(saga, RegistrationStep.Releasing, SagaStatus.Compensating);
    AssertReleases(saga, CompanyId);
    Assert.That(saga.CompanyToDelete, Is.EqualTo(CompanyId));
  }

  [Test]
  [Category("HU4")]
  public void EndsWhenBothParticipantsConfirmTheRelease()
  {
    var saga = Stored(AtReleasing());

    Assert.That(saga.UserReleased(Start), Is.True);
    Assert.That(saga.UserReleased(Start), Is.False, "respuesta repetida");
    AssertState(saga, RegistrationStep.Releasing, SagaStatus.Compensating);
    Assert.That(saga.AddressReleased(Start), Is.True);

    AssertState(saga, RegistrationStep.Failed, SagaStatus.Failed);
    Assert.That(saga.Data, Is.EqualTo(new CompanyRegistrationData { AddressId = AddressId, CompanyId = CompanyId }));
  }

  [Test]
  [Category("HU4")]
  public void ResendsTheStepUntilItsDeadlineAndThenReleases()
  {
    var saga = Stored(AtRegisteringAddress());
    List<double> attempts = [];
    var now = Start;
    while (string.Compare(saga.Status, SagaStatus.Running, StringComparison.Ordinal) == 0)
    {
      now = saga.Instance.NextAttemptAt!.Value;
      Assert.That(saga.Retry(now.AddTicks(-1)), Is.False, "antes de tiempo");
      saga = Stored(saga);
      saga.Retry(now);
      attempts.Add((now - Start).TotalSeconds);
    }

    Assert.That(attempts, Is.EqualTo([3d, 6, 9, 10]));
    AssertState(saga, RegistrationStep.Releasing, SagaStatus.Compensating);
    Assert.That(saga.Failure!.Reason, Is.EqualTo(SagaFailureReason.Unavailable));
  }

  [Test]
  [Category("HU4")]
  public void ReleasesAreResentWithGrowingIntervalsUpToFiveMinutes()
  {
    var saga = Stored(AtReleasing());
    saga.AddressReleased(Start);
    List<double> intervals = [];
    for (var attempt = 0; attempt < 8; attempt++)
    {
      saga = Stored(saga);
      var now = saga.Instance.NextAttemptAt!.Value;
      saga.Retry(now);
      intervals.Add((saga.Instance.NextAttemptAt!.Value - now).TotalSeconds);
    }

    Assert.That(intervals, Is.EqualTo([10d, 20, 40, 80, 160, 300, 300, 300]));
    Assert.That(saga.Messages, Is.EqualTo([new ReleaseUser(saga.Id, "es-MX", CompanyId)]), "solo lo que falta");
  }

  [Test]
  [Category("HU4")]
  public void AnAbandonedValidationFails()
  {
    var saga = CompanyRegistrationSaga.Begin("es-MX", "ana@empresa.mx", Start);
    saga.UserValidated(ValidUser(saga), Start);

    Assert.That(saga.Retry(Start + CompanyRegistrationSaga.StepTimeout), Is.True);

    AssertState(saga, RegistrationStep.Failed, SagaStatus.Failed);
    Assert.That(saga.Data, Is.EqualTo(new CompanyRegistrationData()));
  }

  private static CompanyRegistrationSaga AtRegisteringAddress()
  {
    var saga = CompanyRegistrationSaga.Begin("es-MX", "ana@empresa.mx", Start);
    saga.UserValidated(ValidUser(saga), Start);
    saga.Start(Company, Address, Start);
    return Stored(saga);
  }

  private static CompanyRegistrationSaga AtRegisteringUser()
  {
    var saga = AtRegisteringAddress();
    saga.AddressRegistered(ValidAddress(saga), Start);
    saga.CompanySaved(CompanyId);
    return Stored(saga);
  }

  private static CompanyRegistrationSaga AtReleasing()
  {
    var saga = AtRegisteringUser();
    saga.UserRegistered(new UserRegistered(saga.Id, MessageOutcome.Failed, [], null), Start);
    return saga;
  }

  /// <summary>
  /// La saga tal como se vuelve a leer de la base, sin los mensajes ya enviados.
  /// </summary>
  private static CompanyRegistrationSaga Stored(CompanyRegistrationSaga saga) => new(saga.Instance);

  private static UserValidated ValidUser(CompanyRegistrationSaga saga) =>
    new(saga.Id, MessageOutcome.Succeeded, [], Hash, RoleId);

  private static AddressRegistered ValidAddress(CompanyRegistrationSaga saga) =>
    new(saga.Id, MessageOutcome.Succeeded, [], AddressId);

  private static UserRegistered CreatedUser(CompanyRegistrationSaga saga) =>
    new(saga.Id, MessageOutcome.Succeeded, [], UserId);

  private static void AssertReleases(CompanyRegistrationSaga saga, long? companyId) =>
    Assert.That(
      saga.Messages,
      Is.EqualTo((ISagaMessage[])
      [
        new ReleaseUser(saga.Id, "es-MX", companyId), new ReleaseAddress(saga.Id, "es-MX")
      ]));

  private static void AssertState(CompanyRegistrationSaga saga, string step, string status) =>
    Assert.That((saga.Step, saga.Status), Is.EqualTo((step, status)));
}
