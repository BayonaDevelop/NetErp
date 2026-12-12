using Addresses.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Addresses.Infrastructure.Persistence.Configurations;

public sealed class MunicipalityConfiguration : IEntityTypeConfiguration<Municipality>
{
  public void Configure(EntityTypeBuilder<Municipality> builder)
  {
    builder.ToTable("Municipality");
    builder.HasKey(municipality => municipality.Id);
    builder.Property(municipality => municipality.Iso).HasMaxLength(10);
    builder.HasOne(municipality => municipality.City)
      .WithMany(city => city.Municipalities)
      .HasForeignKey(municipality => municipality.CityId);
  }
}
