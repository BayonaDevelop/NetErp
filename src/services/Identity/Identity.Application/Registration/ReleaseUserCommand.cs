using Commons.Mediator;

namespace Identity.Application.Registration;

/// <summary>
/// Devuelve verdadero si había un usuario que borrar.
/// </summary>
public sealed record ReleaseUserCommand(Guid SagaId, long? CompanyId) : ICommand<bool>;
