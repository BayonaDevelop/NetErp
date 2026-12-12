using Addresses.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Addresses.Infrastructure.Persistence.Configurations;

public sealed class StreetConfiguration : IEntityTypeConfiguration<Street>
{
  public void Configure(EntityTypeBuilder<Street> builder)
  {
    builder.ToTable("Street");
    builder.HasKey(street => street.Id);
    builder.HasOne(street => street.Settlement)
      .WithMany(settlement => settlement.Streets)
      .HasForeignKey(street => street.SettlementId);
  }
}
