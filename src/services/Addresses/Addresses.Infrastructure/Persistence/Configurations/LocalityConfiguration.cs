using Addresses.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Addresses.Infrastructure.Persistence.Configurations;

public sealed class LocalityConfiguration : IEntityTypeConfiguration<Locality>
{
  public void Configure(EntityTypeBuilder<Locality> builder)
  {
    builder.ToTable("Locality");
    builder.HasKey(locality => locality.Id);
    builder.Property(locality => locality.Latitude).HasPrecision(16, 8);
    builder.Property(locality => locality.Longitude).HasPrecision(16, 8);
    builder.HasOne(locality => locality.Municipality)
      .WithMany(municipality => municipality.Localities)
      .HasForeignKey(locality => locality.MunicipalityId);
  }
}
