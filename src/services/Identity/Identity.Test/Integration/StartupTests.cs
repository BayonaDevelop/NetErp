using Microsoft.Extensions.Options;

namespace Identity.Test.Integration;

[TestFixture]
public sealed class StartupTests
{
  [TestCase(null)]
  [TestCase("")]
  [TestCase("   ")]
  public void ApiDoesNotStartWithoutConnectionString(string? connectionString)
  {
    using var factory = new IdentityApiFactory(connectionString, IdentityApiFactory.TestSigningKey, "10");

    var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

    Assert.That(exception!.Message, Does.Contain("ConnectionStrings:Identity"));
  }

  [TestCase(null)]
  [TestCase("")]
  [TestCase("bm8tZXMtYmFzZTY0")]
  [TestCase("no es base64")]
  public void ApiDoesNotStartWithAnInvalidSigningKey(string? signingKey)
  {
    using var factory = new IdentityApiFactory(SqlServerFixture.ConnectionString, signingKey, "10");

    var exception = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());

    Assert.That(exception!.Message, Does.Contain("TokenSigningKey"));
  }

  [TestCase("0")]
  [TestCase("1441")]
  [TestCase("-5")]
  public void ApiDoesNotStartWithATimeOutOutOfRange(string tokenTimeOut)
  {
    using var factory = new IdentityApiFactory(
      SqlServerFixture.ConnectionString, IdentityApiFactory.TestSigningKey, tokenTimeOut);

    var exception = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());

    Assert.That(exception!.Message, Does.Contain("TokenTimeOut"));
  }

  [Test]
  public void ApiDoesNotStartWithANonNumericTimeOut()
  {
    using var factory = new IdentityApiFactory(
      SqlServerFixture.ConnectionString, IdentityApiFactory.TestSigningKey, "abc");

    var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

    Assert.That(exception!.Message, Does.Contain("TokenTimeOut"));
  }

  [TestCase("1")]
  [TestCase("1440")]
  public void ApiStartsWithATimeOutInRange(string tokenTimeOut)
  {
    using var factory = new IdentityApiFactory(
      SqlServerFixture.ConnectionString, IdentityApiFactory.TestSigningKey, tokenTimeOut);

    Assert.DoesNotThrow(() => factory.CreateClient().Dispose());
  }
}
