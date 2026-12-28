using System.Text.Json;
using Commons.Messaging.Contracts;
using Commons.Messaging.Sagas;
using Company.Application.Contracts;
using CompanyEntity = Company.Domain.Entities.Company;

namespace Company.Application.Registration.Saga;

/// <summary>
/// Pasos del alta de una empresa. Cada transición cambia el estado y deja preparados los mensajes y el cambio
/// en la empresa, que <see cref="ISagaStore"/> guarda juntos. Una transición devuelve falso si no corresponde
/// al paso actual: el mensaje es repetido o llegó tarde y se descarta.
/// </summary>
public sealed class CompanyRegistrationSaga(SagaInstance instance)
{
  public const string SagaType = "company.registration";
  public const int AlertAttempts = 5;

  public static readonly TimeSpan StepTimeout = TimeSpan.FromSeconds(10);
  public static readonly TimeSpan ResendInterval = TimeSpan.FromSeconds(3);
  public static readonly TimeSpan ReleaseInterval = TimeSpan.FromSeconds(5);
  public static readonly TimeSpan MaximumReleaseInterval = TimeSpan.FromMinutes(5);

  private const string AddressSection = "Address";
  private const string UserSection = "User";

  private readonly List<ISagaMessage> _messages = [];

  public SagaInstance Instance { get; } = instance;

  public Guid Id => Instance.Id;

  public string Step => Instance.Step;

  public string Status => Instance.Status;

  public CompanyRegistrationData Data { get; private set; } =
    Deserialize<CompanyRegistrationData>(instance.Data) ?? new CompanyRegistrationData();

  public SagaFailure? Failure { get; private set; } = Deserialize<SagaFailure>(instance.Failure);

  public IReadOnlyList<ISagaMessage> Messages => _messages;

  public CompanyEntity? CompanyToSave { get; private set; }

  public long? CompanyToDelete { get; private set; }

  public bool IsUserValidated => Data.PasswordHash is not null;

  public static CompanyRegistrationSaga Begin(string language, string? email, DateTime now)
  {
    CompanyRegistrationSaga saga = new(new SagaInstance
    {
      Id = Guid.CreateVersion7(),
      SagaType = SagaType,
      Language = language,
      CreatedAt = now
    });
    saga.Update(saga.Data with { Email = email?.Trim() });
    saga.MoveTo(RegistrationStep.ValidatingUser, SagaStatus.Running, now, StepTimeout);
    return saga;
  }

  public bool UserValidated(UserValidated answer, DateTime now)
  {
    if (!IsIn(RegistrationStep.ValidatingUser) || IsUserValidated)
    {
      return false;
    }

    if (answer.Outcome == MessageOutcome.Succeeded)
    {
      Update(Data with { PasswordHash = answer.PasswordHash, RoleId = answer.RoleId });
    }
    else
    {
      Fail(SagaFailure.From(answer.Outcome, answer.Errors, UserSection), now);
    }

    return true;
  }

  public bool Start(CompanyData company, AddressDataDTO address, DateTime now)
  {
    if (!IsIn(RegistrationStep.ValidatingUser) || !IsUserValidated)
    {
      return false;
    }

    Update(Data with { Company = company, Address = address });
    MoveTo(RegistrationStep.RegisteringAddress, SagaStatus.Running, now, ResendInterval);
    SendPendingOrders();
    return true;
  }

  public bool AddressRegistered(AddressRegistered answer, DateTime now)
  {
    if (!IsIn(RegistrationStep.RegisteringAddress))
    {
      return false;
    }

    if (answer.Outcome != MessageOutcome.Succeeded)
    {
      Release(SagaFailure.From(answer.Outcome, answer.Errors, AddressSection), now);
      return true;
    }

    var company = Data.Company!;
    Update(Data with { AddressId = answer.AddressId });
    CompanyToSave = new CompanyEntity
    {
      AddressId = answer.AddressId,
      Rfc = company.Rfc,
      Curp = company.Curp,
      LegalName = company.LegalName,
      CommercialName = company.CommercialName,
      TaxRegime = company.TaxRegime
    };
    MoveTo(RegistrationStep.RegisteringUser, SagaStatus.Running, now, ResendInterval);
    return true;
  }

  /// <summary>
  /// La base ya asignó el identificador: ahora se puede pedir el usuario de la empresa.
  /// </summary>
  public void CompanySaved(long companyId)
  {
    CompanyToSave = null;
    Update(Data with { CompanyId = companyId });
    SendPendingOrders();
  }

  public bool CompanyRejected(MessageErrorDTO error, DateTime now)
  {
    if (!IsIn(RegistrationStep.RegisteringAddress))
    {
      return false;
    }

    Release(SagaFailure.Rejected([error]), now);
    return true;
  }

  public bool UserRegistered(UserRegistered answer, DateTime now)
  {
    if (!IsIn(RegistrationStep.RegisteringUser))
    {
      return false;
    }

    if (answer.Outcome == MessageOutcome.Succeeded)
    {
      Update(Data with { UserId = answer.UserId });
      Finish(RegistrationStep.Completed, SagaStatus.Completed, now);
    }
    else
    {
      Release(SagaFailure.From(answer.Outcome, answer.Errors, UserSection), now);
    }

    return true;
  }

  public bool UserReleased(DateTime now) => Released(Data with { IsUserReleased = true }, now);

  public bool AddressReleased(DateTime now) => Released(Data with { IsAddressReleased = true }, now);

  /// <summary>
  /// Se cumplió el plazo sin respuesta: reenvía lo pendiente o, si venció el paso, revierte.
  /// </summary>
  public bool Retry(DateTime now)
  {
    if (Instance.NextAttemptAt is not { } nextAttemptAt || nextAttemptAt > now)
    {
      return false;
    }

    if (IsIn(RegistrationStep.Releasing))
    {
      Instance.Attempts++;
      Instance.NextAttemptAt = now + ReleaseIntervalAfter(Instance.Attempts);
      SendPendingOrders();
      return true;
    }

    var deadline = Instance.StepStartedAt + StepTimeout;
    if (IsIn(RegistrationStep.ValidatingUser))
    {
      Fail(SagaFailure.Unavailable, now);
    }
    else if (now >= deadline)
    {
      Release(SagaFailure.Unavailable, now);
    }
    else
    {
      Instance.Attempts++;
      var next = now + ResendInterval;
      Instance.NextAttemptAt = next < deadline ? next : deadline;
      SendPendingOrders();
    }

    return true;
  }

  private bool Released(CompanyRegistrationData data, DateTime now)
  {
    if (!IsIn(RegistrationStep.Releasing) || data == Data)
    {
      return false;
    }

    Update(data);
    if (data is { IsUserReleased: true, IsAddressReleased: true })
    {
      Finish(RegistrationStep.Failed, SagaStatus.Failed, now);
    }

    return true;
  }

  private void Release(SagaFailure failure, DateTime now)
  {
    SetFailure(failure);
    CompanyToDelete = Data.CompanyId;
    MoveTo(RegistrationStep.Releasing, SagaStatus.Compensating, now, ReleaseInterval);
    SendPendingOrders();
  }

  private void Fail(SagaFailure failure, DateTime now)
  {
    SetFailure(failure);
    Finish(RegistrationStep.Failed, SagaStatus.Failed, now);
  }

  private void Finish(string step, string status, DateTime now)
  {
    Update(Data.KeepOnlyIdentifiers());
    MoveTo(step, status, now, nextAttemptIn: null);
  }

  private void SendPendingOrders()
  {
    switch (Step)
    {
      case RegistrationStep.RegisteringAddress:
        _messages.Add(new RegisterAddress(Id, Instance.Language, Data.Address!));
        break;
      case RegistrationStep.RegisteringUser:
        _messages.Add(new RegisterUser(
          Id, Instance.Language, Data.CompanyId!.Value, Data.Email!, Data.PasswordHash!, Data.RoleId!.Value));
        break;
      case RegistrationStep.Releasing:
        if (!Data.IsUserReleased)
        {
          _messages.Add(new ReleaseUser(Id, Instance.Language, Data.CompanyId));
        }

        if (!Data.IsAddressReleased)
        {
          _messages.Add(new ReleaseAddress(Id, Instance.Language));
        }

        break;
    }
  }

  private void MoveTo(string step, string status, DateTime now, TimeSpan? nextAttemptIn)
  {
    Instance.Step = step;
    Instance.Status = status;
    Instance.Attempts = 0;
    Instance.StepStartedAt = now;
    Instance.NextAttemptAt = now + nextAttemptIn;
  }

  private void Update(CompanyRegistrationData data)
  {
    Data = data;
    Instance.Data = JsonSerializer.Serialize(data);
  }

  private void SetFailure(SagaFailure failure)
  {
    Failure = failure;
    Instance.Failure = JsonSerializer.Serialize(failure);
  }

  private bool IsIn(string step) => string.Compare(Step, step, StringComparison.Ordinal) == 0;

  private static TimeSpan ReleaseIntervalAfter(int attempts)
  {
    var interval = ReleaseInterval * Math.Pow(2, Math.Min(attempts, 10));
    return interval < MaximumReleaseInterval ? interval : MaximumReleaseInterval;
  }

  private static T? Deserialize<T>(string? json) where T : class =>
    json is null ? null : JsonSerializer.Deserialize<T>(json);
}
