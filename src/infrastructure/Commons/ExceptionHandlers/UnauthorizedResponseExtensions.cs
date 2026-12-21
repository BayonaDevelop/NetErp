using Commons.I18n;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Commons.ExceptionHandlers;

public static class UnauthorizedResponseExtensions
{
  public static async Task WriteUnauthorizedProblemAsync(this HttpContext context, CancellationToken cancellationToken)
  {
    var localizer = context.RequestServices.GetRequiredService<ResxLocalizer>();
    var problem = new ProblemDetails
    {
      Status = StatusCodes.Status401Unauthorized,
      Title = localizer[CommonMessages.UnauthorizedTitle],
      Detail = localizer[CommonMessages.UnauthorizedDetail]
    };
    await context.WriteProblemAsync(problem, cancellationToken).ConfigureAwait(false);
  }
}
