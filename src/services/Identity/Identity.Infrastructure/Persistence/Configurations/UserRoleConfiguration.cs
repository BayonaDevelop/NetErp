using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Infrastructure.Persistence.Configurations;

public sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
  public void Configure(EntityTypeBuilder<UserRole> builder)
  {
    builder.ToTable("UserRoles");
    builder.HasKey(userRole => new { userRole.UserId, userRole.RoleId }).HasName("PK_UserRoles");
    builder.HasOne(userRole => userRole.User)
      .WithMany(user => user.UserRoles)
      .HasForeignKey(userRole => userRole.UserId)
      .HasConstraintName("FK_UserRoles_Users");
    builder.HasOne(userRole => userRole.Role)
      .WithMany(role => role.UserRoles)
      .HasForeignKey(userRole => userRole.RoleId)
      .HasConstraintName("FK_UserRoles_Roles");
  }
}
