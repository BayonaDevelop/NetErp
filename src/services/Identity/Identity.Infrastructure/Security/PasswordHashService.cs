using Identity.Application.Security;
using Identity.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Identity.Infrastructure.Security;

public sealed class PasswordHashService : IPasswordHashService
{
  private static readonly PasswordHasher<User> Hasher = new();
  private static readonly User AnyUser = new();
  private static readonly Lazy<string> HashWithoutAccount = new(() => Hasher.HashPassword(AnyUser, $"{Guid.NewGuid()}"));

  public string Hash(string password) => Hasher.HashPassword(AnyUser, password);

  public bool Verify(string passwordHash, string password) =>
    Hasher.VerifyHashedPassword(AnyUser, passwordHash, password) != PasswordVerificationResult.Failed;

  public void VerifyWithoutAccount(string password) => Verify(HashWithoutAccount.Value, password);
}
