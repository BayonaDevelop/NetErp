using Addresses.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Addresses.Infrastructure.Persistence.Configurations;

public sealed class AddressConfiguration : IEntityTypeConfiguration<Address>
{
  public void Configure(EntityTypeBuilder<Address> builder)
  {
    builder.ToTable("Addresses");
    builder.HasKey(address => address.Id);
    builder.Property(address => address.ZipCode).HasMaxLength(15);
    builder.Property(address => address.InternalNumber).HasMaxLength(10);
    builder.Property(address => address.ExternalNumber).HasMaxLength(10);
    builder.HasOne(address => address.Street).WithMany().HasForeignKey(address => address.StreetId);
    builder.HasOne(address => address.StreetA).WithMany().HasForeignKey(address => address.StreetAId);
    builder.HasOne(address => address.StreetB).WithMany().HasForeignKey(address => address.StreetBId);
  }
}
