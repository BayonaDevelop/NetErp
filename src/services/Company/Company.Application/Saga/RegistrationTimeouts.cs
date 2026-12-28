using System.Diagnostics.CodeAnalysis;
using Saga.Orchestration;

namespace Company.Application.Saga;

/// <summary>
/// Tiempos de espera de la petición de alta. El total supera la suma de los tres pasos de ida.
/// </summary>
public sealed record RegistrationTimeouts : SagaTimeouts
{
  [SetsRequiredMembers]
  public RegistrationTimeouts()
  {
    Request = TimeSpan.FromSeconds(35);
    PollingInterval = TimeSpan.FromMilliseconds(100);
  }

  public TimeSpan UserValidation { get; init; } = CompanyRegistrationSaga.StepTimeout;
}
