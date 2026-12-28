namespace Identity.Application.Security;

public sealed record ValidatedUser(string PasswordHash, int RoleId);
