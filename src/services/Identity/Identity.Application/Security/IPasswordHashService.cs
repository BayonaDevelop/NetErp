namespace Identity.Application.Security;

public interface IPasswordHashService
{
  string Hash(string password);

  bool Verify(string passwordHash, string password);

  void VerifyWithoutAccount(string password);
}
