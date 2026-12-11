using Addresses.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Addresses.Infrastructure.Persistence.Configurations;

public sealed class SettlementTypeConfiguration : IEntityTypeConfiguration<SettlementType>
{
  public void Configure(EntityTypeBuilder<SettlementType> builder)
  {
    builder.ToTable("SettlementType");
    builder.HasKey(settlementType => settlementType.Id);
  }
}
