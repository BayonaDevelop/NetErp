using Identity.Application.Roles;

namespace Identity.Application.Users;

public sealed record CompanyUserDTO(int Id, string Email, bool IsActive, RoleDTO? Role);
