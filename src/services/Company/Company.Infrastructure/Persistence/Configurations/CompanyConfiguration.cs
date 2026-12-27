using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CompanyEntity = Company.Domain.Entities.Company;

namespace Company.Infrastructure.Persistence.Configurations;

public sealed class CompanyConfiguration : IEntityTypeConfiguration<CompanyEntity>
{
  public void Configure(EntityTypeBuilder<CompanyEntity> builder)
  {
    builder.ToTable("Company");
    builder.HasKey(company => company.Id).HasName("pk_Company");
    builder.Property(company => company.Rfc).HasMaxLength(13).IsUnicode(false);
    builder.Property(company => company.Curp).HasMaxLength(18);
    builder.Property(company => company.TaxRegime).HasMaxLength(TaxRegimeConfiguration.CodeLength);
    builder.HasOne(company => company.Regime)
      .WithMany(regime => regime.Companies)
      .HasForeignKey(company => company.TaxRegime)
      .HasConstraintName("FK_Company_TaxRegimes");
  }
}
