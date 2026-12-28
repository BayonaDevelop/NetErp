namespace Identity.Application.Registration;

public sealed record ValidatedUser(string PasswordHash, int RoleId);
