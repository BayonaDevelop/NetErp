namespace Identity.Application.Dto.Responses;

public sealed record CompanyUsersPageDTO(IReadOnlyList<CompanyUserDTO> Items, int TotalCount);
