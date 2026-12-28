using Commons.Mediator;
using Company.Application.Dto.Requests;
using Company.Application.Dto.Responses;
using Company.Application.Saga;
using Saga.Orchestration;

namespace Company.Application.Commands;

/// <summary>
/// Continúa la saga que abrió la validación y espera su resultado. Si algo falla, responde en cuanto la
/// reversión queda registrada, sin esperar a que termine.
/// </summary>
public sealed class RegisterCompanyCommandHandler(
  ISagaStore<CompanyRegistrationSaga> store, SagaWaiter<CompanyRegistrationSaga> waiter, RegistrationContext registration, RegistrationTimeouts timeouts,
  TimeProvider clock) : ICommandHandler<RegisterCompanyCommand, CompanyRegisteredDTO>
{
  public async Task<CompanyRegisteredDTO> HandleAsync(
    RegisterCompanyCommand command, CancellationToken cancellationToken)
  {
    await StartAsync(command.Company, cancellationToken).ConfigureAwait(false);
    var saga = await waiter
      .WaitAsync(registration.SagaId, IsFinished, timeouts.Request, cancellationToken)
      .ConfigureAwait(false);
    if (saga.Failure is { } failure)
    {
      throw failure.ToException();
    }

    return new CompanyRegisteredDTO(saga.Data.CompanyId!.Value, saga.Data.AddressId!.Value, saga.Data.UserId!.Value);
  }

  private async Task StartAsync(RegisterCompanyDTO company, CancellationToken cancellationToken)
  {
    var saga = await store.FindAsync(registration.SagaId, cancellationToken).ConfigureAwait(false);
    CompanyData data = new(
      company.Rfc!, company.Curp, company.LegalName!, company.CommercialName, company.TaxRegime!);
    if (saga?.Start(data, company.Address!.ToMessage(), clock.GetUtcNow().UtcDateTime) == true)
    {
      await store.SaveAsync(saga, cancellationToken).ConfigureAwait(false);
    }
  }

  private static bool IsFinished(CompanyRegistrationSaga saga) =>
    string.Compare(saga.Status, SagaStatus.Running, StringComparison.Ordinal) != 0;
}
