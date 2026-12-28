using Commons.Mediator;
using Company.Application.Dto.Requests;
using Saga.Contracts;

namespace Company.Application.Commands;

/// <summary>
/// Abre la saga y pide a Identity validar el correo y la contraseña. Devuelve los errores encontrados.
/// </summary>
public sealed record ValidateAdministratorCommand(CompanyUserDTO User) : ICommand<IReadOnlyList<MessageErrorDTO>>;
