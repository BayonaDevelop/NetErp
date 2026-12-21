using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Infrastructure.Persistence.Configurations;

public sealed class LoginAttemptConfiguration : IEntityTypeConfiguration<LoginAttempt>
{
  public const int IpAddressMaximumLength = 64;

  public void Configure(EntityTypeBuilder<LoginAttempt> builder)
  {
    builder.ToTable("LoginAttempts");
    builder.HasKey(attempt => attempt.Id);
    builder.Property(attempt => attempt.Email).HasMaxLength(UserConfiguration.EmailMaximumLength);
    builder.Property(attempt => attempt.IpAddress).HasMaxLength(IpAddressMaximumLength);
    builder.HasOne(attempt => attempt.User)
      .WithMany(user => user.LoginAttempts)
      .HasForeignKey(attempt => attempt.UserId)
      .OnDelete(DeleteBehavior.SetNull)
      .HasConstraintName("FK_LoginAttempts_Users");
  }
}
