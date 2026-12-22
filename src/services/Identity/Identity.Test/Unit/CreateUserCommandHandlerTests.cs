using Identity.Application.Users;
using Identity.Infrastructure.Security;

namespace Identity.Test.Unit;

[TestFixture]
public sealed class CreateUserCommandHandlerTests
{
  [Test]
  public async Task GeneratesADifferentIdForEachUserAsync()
  {
    var repository = new StubUserRepository();
    var handler = new CreateUserCommandHandler(repository, new PasswordHashService());
    var command = new CreateUserCommand(
      new CreateUserDTO { Email = "ana@empresa.mx", Password = "Secreta123", CompanyId = 1, RoleId = 2 });

    var first = await handler.HandleAsync(command, CancellationToken.None).ConfigureAwait(false);
    var second = await handler.HandleAsync(command, CancellationToken.None).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(first.Id, Is.Not.EqualTo(Guid.Empty));
      Assert.That(second.Id, Is.Not.EqualTo(first.Id));
      Assert.That(repository.Added.Select(user => user.Id), Is.EqualTo([first.Id, second.Id]));
    });
  }
}
