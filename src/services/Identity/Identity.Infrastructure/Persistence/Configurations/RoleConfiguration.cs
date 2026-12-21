using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Infrastructure.Persistence.Configurations;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
  public void Configure(EntityTypeBuilder<Role> builder)
  {
    builder.ToTable("Roles");
    builder.HasKey(role => role.Id);
    builder.Property(role => role.Name).HasMaxLength(100);
    builder.Property(role => role.NormalizedName).HasMaxLength(100);
    builder.HasIndex(role => role.Name).IsUnique().HasDatabaseName("UQ_Roles_Name");
  }
}
