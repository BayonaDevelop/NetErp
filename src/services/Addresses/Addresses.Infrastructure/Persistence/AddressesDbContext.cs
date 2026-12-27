using Addresses.Domain.Entities;
using Commons.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Addresses.Infrastructure.Persistence;

public class AddressesDbContext(DbContextOptions<AddressesDbContext> options) : DbContext(options)
{
  public const string Schema = "addresses";

  public DbSet<Country> Countries => Set<Country>();
  public DbSet<City> Cities => Set<City>();
  public DbSet<Municipality> Municipalities => Set<Municipality>();
  public DbSet<Locality> Localities => Set<Locality>();
  public DbSet<SettlementType> SettlementTypes => Set<SettlementType>();
  public DbSet<Settlement> Settlements => Set<Settlement>();
  public DbSet<Street> Streets => Set<Street>();
  public DbSet<Address> Addresses => Set<Address>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    modelBuilder.HasDefaultSchema(Schema);
    modelBuilder.ApplyConfigurationsFromAssembly(typeof(AddressesDbContext).Assembly);
    modelBuilder.AddSagaParticipation();
  }
}
