namespace Identity.Application.Dto.Responses;

public sealed record UserDTO(Guid Id, string Email, bool IsActive);
