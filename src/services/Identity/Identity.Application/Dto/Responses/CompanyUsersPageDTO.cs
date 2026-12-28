namespace Identity.Application.Users;

public sealed record CompanyUsersPageDTO(IReadOnlyList<CompanyUserDTO> Items, int TotalCount);
