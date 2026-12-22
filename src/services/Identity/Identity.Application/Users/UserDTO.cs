namespace Identity.Application.Users;

public sealed record UserDTO(Guid Id, string Email, bool IsActive);
