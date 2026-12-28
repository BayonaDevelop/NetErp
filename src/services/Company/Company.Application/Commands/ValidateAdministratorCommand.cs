using Commons.Mediator;
using Commons.Messaging.Contracts;

namespace Company.Application.Registration;

/// <summary>
/// Abre la saga y pide a Identity validar el correo y la contraseña. Devuelve los errores encontrados.
/// </summary>
public sealed record ValidateAdministratorCommand(CompanyUserDTO User) : ICommand<IReadOnlyList<MessageErrorDTO>>;
