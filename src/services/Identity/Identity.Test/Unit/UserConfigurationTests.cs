using Identity.Domain.Entities;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Identity.Test.Unit;

[TestFixture]
public sealed class UserConfigurationTests
{
  [Test]
  public void EmailIsUniqueByItself()
  {
    using var context = new IdentityDbContext(
      new DbContextOptionsBuilder<IdentityDbContext>().UseSqlServer("Server=unused").Options);

    var index = context.Model.FindEntityType(typeof(User))!.GetIndexes().Single(item => item.IsUnique);

    Assert.Multiple(() =>
    {
      Assert.That(index.Properties.Select(property => property.Name), Is.EqualTo([nameof(User.Email)]));
      Assert.That(index.GetDatabaseName(), Is.EqualTo("UQ_Users_Email"));
    });
  }
}
