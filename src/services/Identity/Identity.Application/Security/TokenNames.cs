namespace Identity.Application.Security;

public static class TokenNames
{
  public const string Issuer = "neterp-identity";
  public const string Audience = "neterp";
  public const string CompanyIdClaim = "company_id";
  public const string RoleClaim = "role";
  public const string BearerType = "Bearer";
}
