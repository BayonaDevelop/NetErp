using System.Globalization;
using System.Reflection;
using Commons.I18n;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Commons.AppServices;

public static class InfrastructureServicesExtensions
{
  public static IServiceCollection RegistrationOfInfrastructureServices<TContext>(
    this IServiceCollection services, IConfiguration configuration, Assembly infrastructureAssembly, string specName)
    where TContext : DbContext
  {
    var connectionString = configuration.GetConnectionString(specName);
    if (string.IsNullOrWhiteSpace(connectionString))
    {
      var message = CommonMessages.Resources.GetString(CommonMessages.ConnectionStringMissing)!;
      throw new InvalidOperationException(string.Format(CultureInfo.CurrentCulture, message, specName));
    }

    // El error de clave repetida incluye el valor (por ejemplo, un RFC o un correo): no debe llegar a los registros.
    services.AddDbContext<TContext>(options => options
      .UseSqlServer(connectionString)
      .ConfigureWarnings(warnings => warnings.Ignore(CoreEventId.SaveChangesFailed)));

    var implementations =
      from type in infrastructureAssembly.GetExportedTypes()
      where type is { IsClass: true, IsAbstract: false }
      from contract in type.GetInterfaces()
      where string.Compare(contract.Name, $"I{type.Name}", StringComparison.Ordinal) == 0
      select (contract, type);
    foreach (var (contract, type) in implementations)
    {
      services.AddScoped(contract, type);
    }

    return services;
  }
}
