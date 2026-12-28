using Identity.Application.Commands;
using Identity.Application.Dto.Requests;
using Identity.Infrastructure.Security;

namespace Identity.Test.Unit;

[TestFixture]
public sealed class CreateUserCommandHandlerTests
{
  private static readonly CreateUserCommand Command = new(
    new CreateUserDTO { Email = "ana@empresa.mx", Password = "Secreta123", CompanyId = 1, RoleId = 2 });

  private StubUserRepository _repository = null!;
  private CreateUserCommandHandler _handler = null!;

  [SetUp]
  public void CreateHandler()
  {
    _repository = new StubUserRepository();
    _handler = new CreateUserCommandHandler(_repository, new PasswordHashService());
  }

  [Test]
  [Category("FR-004")]
  public async Task EqualPasswordsAreStoredAsDifferentHashesAsync()
  {
    await _handler.HandleAsync(Command, CancellationToken.None).ConfigureAwait(false);
    await _handler.HandleAsync(Command, CancellationToken.None).ConfigureAwait(false);

    string[] hashes = [.. _repository.Added.Select(user => user.PasswordHash)];
    Assert.That(hashes, Is.Unique.And.All.Not.Contain(Command.User.Password));
  }
}
