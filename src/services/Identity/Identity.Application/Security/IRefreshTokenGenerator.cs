namespace Identity.Application.Security;

public interface IRefreshTokenGenerator
{
  GeneratedRefreshToken Generate();

  string Hash(string token);
}
