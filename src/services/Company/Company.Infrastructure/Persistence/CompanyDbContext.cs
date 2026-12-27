using Commons.Messaging;
using Commons.Messaging.Sagas;
using Company.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using CompanyEntity = Company.Domain.Entities.Company;

namespace Company.Infrastructure.Persistence;

public class CompanyDbContext(DbContextOptions<CompanyDbContext> options) : DbContext(options)
{
  public const string Schema = "business";
  public const string TaxSchema = "sat";

  public DbSet<CompanyEntity> Companies => Set<CompanyEntity>();
  public DbSet<TaxRegime> TaxRegimes => Set<TaxRegime>();
  public DbSet<SagaInstance> Sagas => Set<SagaInstance>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    modelBuilder.HasDefaultSchema(Schema);
    modelBuilder.ApplyConfigurationsFromAssembly(typeof(CompanyDbContext).Assembly);
    modelBuilder.AddSagaOrchestration();
  }
}
