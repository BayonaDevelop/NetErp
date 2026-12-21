using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
  public const int EmailMaximumLength = 256;

  public void Configure(EntityTypeBuilder<User> builder)
  {
    builder.ToTable("Users");
    builder.HasKey(user => user.Id);
    builder.Property(user => user.Email).HasMaxLength(EmailMaximumLength);
    builder.HasIndex(user => new { user.Email, user.CompanyId })
      .IsUnique()
      .HasDatabaseName("UQ_Users_Email_CompanyId");
  }
}
