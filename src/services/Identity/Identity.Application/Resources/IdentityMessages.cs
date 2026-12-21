using System.Resources;

namespace Identity.Application.Resources;

public static class IdentityMessages
{
  public const string EmailRequired = nameof(EmailRequired);
  public const string EmailInvalid = nameof(EmailInvalid);
  public const string EmailTooLong = nameof(EmailTooLong);
  public const string EmailAlreadyExists = nameof(EmailAlreadyExists);
  public const string PasswordRequired = nameof(PasswordRequired);
  public const string PasswordLength = nameof(PasswordLength);
  public const string PasswordUppercase = nameof(PasswordUppercase);
  public const string PasswordLowercase = nameof(PasswordLowercase);
  public const string PasswordDigit = nameof(PasswordDigit);
  public const string CompanyIdRequired = nameof(CompanyIdRequired);
  public const string CompanyIdNotPositive = nameof(CompanyIdNotPositive);
  public const string CompanyIdNotNumeric = nameof(CompanyIdNotNumeric);
  public const string CompanyIdOutOfRange = nameof(CompanyIdOutOfRange);
  public const string RoleIdRequired = nameof(RoleIdRequired);
  public const string RoleNotFound = nameof(RoleNotFound);
  public const string RefreshTokenRequired = nameof(RefreshTokenRequired);
  public const string InvalidCredentials = nameof(InvalidCredentials);
  public const string AccountLocked = nameof(AccountLocked);
  public const string InvalidRefreshToken = nameof(InvalidRefreshToken);
  public const string UserNotFound = nameof(UserNotFound);
  public const string TokenTimeOutInvalid = nameof(TokenTimeOutInvalid);
  public const string TokenSigningKeyInvalid = nameof(TokenSigningKeyInvalid);
  public const string CreateUserSummary = nameof(CreateUserSummary);
  public const string CreateUserDescription = nameof(CreateUserDescription);
  public const string LoginSummary = nameof(LoginSummary);
  public const string LoginDescription = nameof(LoginDescription);
  public const string RefreshTokenSummary = nameof(RefreshTokenSummary);
  public const string RefreshTokenDescription = nameof(RefreshTokenDescription);
  public const string LogoutSummary = nameof(LogoutSummary);
  public const string LogoutDescription = nameof(LogoutDescription);
  public const string GetCompanyUsersSummary = nameof(GetCompanyUsersSummary);
  public const string GetCompanyUsersDescription = nameof(GetCompanyUsersDescription);
  public const string GetUserSummary = nameof(GetUserSummary);
  public const string GetUserDescription = nameof(GetUserDescription);
  public const string GetRolesSummary = nameof(GetRolesSummary);
  public const string GetRolesDescription = nameof(GetRolesDescription);
  public const string CompanyIdDescription = nameof(CompanyIdDescription);
  public const string UserIdDescription = nameof(UserIdDescription);

  public static ResourceManager Resources { get; } =
    new(typeof(IdentityMessages).FullName!, typeof(IdentityMessages).Assembly);
}
