namespace Company.Application.Saga;

/// <summary>
/// Lleva la saga que abrió la validación del usuario hasta el alta, dentro de la misma petición.
/// </summary>
public sealed class RegistrationContext
{
  public Guid SagaId { get; set; }
}
