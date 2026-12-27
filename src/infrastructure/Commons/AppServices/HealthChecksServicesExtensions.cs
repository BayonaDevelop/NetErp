using Commons.EndPoints;
using Commons.I18n;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Commons.AppServices;

public static class HealthChecksServicesExtensions
{
  private const string SelfCheck = "self";
  private const string DatabaseCheck = "database";

  private static readonly string[] ReportedChecks = [SelfCheck, DatabaseCheck];

  private static readonly HealthReportDTO HealthyExample = new(
    nameof(HealthStatus.Healthy),
    [new HealthCheckDTO(SelfCheck, nameof(HealthStatus.Healthy)),
      new HealthCheckDTO(DatabaseCheck, nameof(HealthStatus.Healthy))]);

  private static readonly HealthReportDTO UnhealthyExample = new(
    nameof(HealthStatus.Unhealthy),
    [new HealthCheckDTO(SelfCheck, nameof(HealthStatus.Healthy)),
      new HealthCheckDTO(DatabaseCheck, nameof(HealthStatus.Unhealthy))]);

  public static IServiceCollection RegistrationOfHealthChecks<TContext>(this IServiceCollection services)
    where TContext : DbContext
  {
    services.AddHealthChecks()
      .AddCheck(SelfCheck, () => HealthCheckResult.Healthy())
      .AddDbContextCheck<TContext>(DatabaseCheck);
    return services;
  }

  public static IEndpointRouteBuilder MapHealthEndpoint(this IEndpointRouteBuilder routes, string specName)
  {
    routes.MapGet($"/api/v1/{specName.ToLowerInvariant()}/health", HandleAsync)
      .WithTags("Health")
      .WithName("GetHealth")
      .WithSummary(CommonMessages.HealthSummary)
      .WithDescription(CommonMessages.HealthDescription)
      .Produces<HealthReportDTO>(StatusCodes.Status200OK)
      .Produces<HealthReportDTO>(StatusCodes.Status503ServiceUnavailable)
      .WithResponseExample(StatusCodes.Status200OK, HealthyExample)
      .WithResponseExample(StatusCodes.Status503ServiceUnavailable, UnhealthyExample);
    return routes;
  }

  private static async Task<JsonHttpResult<HealthReportDTO>> HandleAsync(
    HealthCheckService healthChecks, CancellationToken cancellationToken)
  {
    var report = await healthChecks
      .CheckHealthAsync(check => ReportedChecks.Contains(check.Name, StringComparer.Ordinal), cancellationToken)
      .ConfigureAwait(false);
    var body = new HealthReportDTO(
      report.Status.ToString(),
      [.. report.Entries.Select(entry => new HealthCheckDTO(entry.Key, entry.Value.Status.ToString()))]);
    var status = report.Status == HealthStatus.Healthy
      ? StatusCodes.Status200OK
      : StatusCodes.Status503ServiceUnavailable;
    return TypedResults.Json(body, statusCode: status);
  }
}
