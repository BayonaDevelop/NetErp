using Identity.Domain.Entities;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Identity.Test.Unit;

[TestFixture]
public sealed class UserConfigurationTests
{
  [Test]
  [Category("FR-003")]
  public void TheOnlyUniqueIndexIsTheEmail()
  {
    using var context = new IdentityDbContext(
      new DbContextOptionsBuilder<IdentityDbContext>().UseSqlServer("Server=unused").Options);

    var index = context.Model.FindEntityType(typeof(User))!.GetIndexes().Single(item => item.IsUnique);

    Assert.That(index.GetDatabaseName(), Is.EqualTo("UQ_Users_Email"));
    Assert.That(index.Properties.Select(property => property.Name), Is.EqualTo([nameof(User.Email)]));
  }
}
