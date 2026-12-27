using Commons.Mediator;

namespace Addresses.Application.AddressManagement.Registration;

/// <summary>
/// Devuelve verdadero si había una dirección que borrar.
/// </summary>
public sealed record ReleaseAddressCommand(Guid SagaId) : ICommand<bool>;
