namespace Company.Application.Registration.Saga;

/// <summary>
/// Tiempos de espera de la petición de alta. El total supera la suma de los tres pasos de ida.
/// </summary>
public sealed record RegistrationTimeouts
{
  public TimeSpan Request { get; init; } = TimeSpan.FromSeconds(35);

  public TimeSpan UserValidation { get; init; } = CompanyRegistrationSaga.StepTimeout;

  public TimeSpan PollingInterval { get; init; } = TimeSpan.FromMilliseconds(100);
}
