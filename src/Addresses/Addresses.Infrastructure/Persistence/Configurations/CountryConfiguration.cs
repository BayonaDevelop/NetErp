using Addresses.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Addresses.Infrastructure.Persistence.Configurations;

public sealed class CountryConfiguration : IEntityTypeConfiguration<Country>
{
  public void Configure(EntityTypeBuilder<Country> builder)
  {
    builder.ToTable("Country");
    builder.HasKey(country => country.Id);
    builder.Property(country => country.Id).ValueGeneratedNever();
    builder.Property(country => country.Iso2).HasMaxLength(5);
    builder.Property(country => country.Iso3).HasMaxLength(5);
    builder.Property(country => country.Region).HasMaxLength(120);
  }
}
