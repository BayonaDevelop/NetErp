namespace Identity.Application.Dto.Responses;

public sealed record CompanyUserDTO(Guid Id, string Email, bool IsActive, RoleDTO? Role);
