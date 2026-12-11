using Addresses.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Addresses.Infrastructure.Persistence.Configurations;

public sealed class SettlementConfiguration : IEntityTypeConfiguration<Settlement>
{
  public void Configure(EntityTypeBuilder<Settlement> builder)
  {
    builder.ToTable("Settlement");
    builder.HasKey(settlement => settlement.Id);
    builder.Property(settlement => settlement.ZipCode).HasMaxLength(20);
    builder.HasOne(settlement => settlement.SettlementType)
      .WithMany(settlementType => settlementType.Settlements)
      .HasForeignKey(settlement => settlement.SettlementTypeId);
    builder.HasOne(settlement => settlement.Locality)
      .WithMany(locality => locality.Settlements)
      .HasForeignKey(settlement => settlement.LocalityId);
  }
}
