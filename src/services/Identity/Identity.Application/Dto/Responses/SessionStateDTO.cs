namespace Identity.Application.Dto.Responses;

public sealed record SessionStateDTO(bool UserExists, DateTime? LoggedOutAt);
