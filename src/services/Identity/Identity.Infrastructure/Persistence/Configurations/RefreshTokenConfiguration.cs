using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Infrastructure.Persistence.Configurations;

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
  public void Configure(EntityTypeBuilder<RefreshToken> builder)
  {
    builder.ToTable("RefreshTokens");
    builder.HasKey(token => token.Id);
    builder.Property(token => token.TokenHash).HasMaxLength(256);
    builder.Property(token => token.CreatedByIp).HasMaxLength(LoginAttemptConfiguration.IpAddressMaximumLength);
    builder.HasIndex(token => token.TokenHash).IsUnique().HasDatabaseName("UQ_RefreshTokens_TokenHash");
    builder.HasOne(token => token.User)
      .WithMany(user => user.RefreshTokens)
      .HasForeignKey(token => token.UserId)
      .HasConstraintName("FK_RefreshTokens_Users");
  }
}
