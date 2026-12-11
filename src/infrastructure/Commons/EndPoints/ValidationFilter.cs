using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Commons.EndPoints;

public sealed class ValidationFilter<T> : IEndpointFilter
{
  public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
  {
    var request = context.Arguments.OfType<T>().Single();
    var validator = context.HttpContext.RequestServices.GetRequiredService<IValidator<T>>();
    await validator.ValidateAndThrowAsync(request, context.HttpContext.RequestAborted).ConfigureAwait(false);

    return await next(context).ConfigureAwait(false);
  }
}
