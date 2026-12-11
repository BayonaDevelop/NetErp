using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Commons.ExceptionHandlers;

public static class ExceptionHandlingExtensions
{
  public static IServiceCollection AddExceptionHandling(this IServiceCollection services)
  {
    services.AddProblemDetails();
    services.AddExceptionHandler<ValidationExceptionHandler>();
    services.AddExceptionHandler<GenericExceptionHandler>();
    services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
    return services;
  }
}
