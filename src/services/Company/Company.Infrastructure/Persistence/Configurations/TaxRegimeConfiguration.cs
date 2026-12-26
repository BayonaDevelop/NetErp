using Company.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Company.Infrastructure.Persistence.Configurations;

public sealed class TaxRegimeConfiguration : IEntityTypeConfiguration<TaxRegime>
{
  public const int CodeLength = 3;

  public void Configure(EntityTypeBuilder<TaxRegime> builder)
  {
    builder.ToTable("TaxRegimes", CompanyDbContext.TaxSchema);
    builder.HasKey(regime => regime.Code).HasName("PK_TaxRegimes");
    builder.Property(regime => regime.Code).HasMaxLength(CodeLength);
    builder.Property(regime => regime.Description).HasMaxLength(200);
  }
}
