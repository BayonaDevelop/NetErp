namespace Identity.Application.Session;

public sealed record SessionStateDTO(bool UserExists, DateTime? LoggedOutAt);
