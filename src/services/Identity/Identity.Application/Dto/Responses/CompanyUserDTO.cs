using Identity.Application.Roles;

namespace Identity.Application.Users;

public sealed record CompanyUserDTO(Guid Id, string Email, bool IsActive, RoleDTO? Role);
