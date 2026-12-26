using System.Reflection;
using Commons.EndPoints;
using Commons.ExceptionHandlers;
using Commons.Mediator;
using Commons.Messaging;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Commons.AppServices;

public static class ApplicationServicesExtensions
{
  private static readonly Type[] HandlerTypes = 
    [typeof(ICommandHandler<,>), typeof(IQueryHandler<,>), typeof(IMessageHandler<>)];

  public static IServiceCollection RegistrationOfApplicationServices(
    this IServiceCollection services, Assembly applicationAssembly)
  {
    services.AddScoped<IMediator, Mediator.Mediator>();
    services.AddScoped(typeof(IPipelineBehavior<,>), typeof(CommandValidationExceptionHandler<,>));
    services.AddScoped(typeof(IPipelineBehavior<,>), typeof(CommandUnhandledExceptionHandler<,>));
    services.AddScoped(typeof(IPipelineBehavior<,>), typeof(QueryValidationExceptionHandler<,>));
    services.AddScoped(typeof(IPipelineBehavior<,>), typeof(QueryUnhandledExceptionHandler<,>));
    services.AddScoped<IValidator<PaginationDTO>, PaginationValidator>();
    services.AddValidatorsFromAssembly(applicationAssembly);

    var handlers =
      from type in applicationAssembly.GetExportedTypes()
      where type is { IsAbstract: false, IsInterface: false }
      from contract in type.GetInterfaces()
      where contract.IsGenericType && HandlerTypes.Contains(contract.GetGenericTypeDefinition())
      select (contract, type);
    foreach (var (contract, type) in handlers)
    {
      services.AddScoped(contract, type);
    }

    return services;
  }
}
