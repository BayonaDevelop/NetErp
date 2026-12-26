namespace Identity.Test.Integration;

public static class TestData
{
  public const int AdministratorRoleId = 1;
  public const string AdministratorRoleName = "Administrador";
  public const int SellerRoleId = 2;
  public const string SellerRoleName = "Vendedor";
  public const long CompanyId = 1;
  public const long OtherCompanyId = 2;
  public const string Password = "Secreta123";
  public const string WrongPassword = "Equivocada1";
  public const string Email = "ana@empresa.mx";
  public const string OtherEmail = "luis@empresa.mx";

  public static async Task LoadRolesAsync(CancellationToken cancellationToken) =>
    await SqlServerFixture.ExecuteAsync(
        $"INSERT INTO [sec].[Roles] ([Name], [NormalizedName]) VALUES (N'{AdministratorRoleName}', N'ADMIN'), (N'{SellerRoleName}', NULL);",
        cancellationToken)
      .ConfigureAwait(false);

  public static async Task ResetAsync(CancellationToken cancellationToken) =>
    await SqlServerFixture.ExecuteAsync(
        "DELETE FROM [messaging].[SagaOperations]; DELETE FROM [sec].[RefreshTokens]; DELETE FROM [sec].[LoginAttempts]; DELETE FROM [sec].[UserRoles]; DELETE FROM [sec].[Users];",
        cancellationToken)
      .ConfigureAwait(false);

  public static async Task DeactivateAsync(string email, CancellationToken cancellationToken) =>
    await SqlServerFixture.ExecuteAsync(
        $"UPDATE [sec].[Users] SET [IsActive] = 0 WHERE [Email] = N'{email}'", cancellationToken)
      .ConfigureAwait(false);

  public static object RefreshRequest(string token) => new Dictionary<string, object> { ["refresh_token"] = token };

  public static object NewUser(
    string email = Email, string password = Password, long companyId = CompanyId, int roleId = SellerRoleId) =>
    new Dictionary<string, object> { ["email"] = email, ["password"] = password, ["company_id"] = companyId, ["role_id"] = roleId };

  public static object Credentials(string email = Email, string password = Password, long companyId = CompanyId) =>
    new Dictionary<string, object> { ["email"] = email, ["password"] = password, ["company_id"] = companyId };
}
