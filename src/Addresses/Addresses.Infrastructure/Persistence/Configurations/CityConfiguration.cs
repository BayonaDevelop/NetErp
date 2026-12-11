using Addresses.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Addresses.Infrastructure.Persistence.Configurations;

public sealed class CityConfiguration : IEntityTypeConfiguration<City>
{
  public void Configure(EntityTypeBuilder<City> builder)
  {
    builder.ToTable("City");
    builder.HasKey(city => city.Id);
    builder.Property(city => city.Id).ValueGeneratedNever();
    builder.Property(city => city.Iso).HasMaxLength(10);
    builder.HasOne(city => city.Country).WithMany(country => country.Cities).HasForeignKey(city => city.CountryId);
  }
}
