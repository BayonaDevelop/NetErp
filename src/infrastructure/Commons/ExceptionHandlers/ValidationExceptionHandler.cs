using System.Text.Json;
using Commons.I18n;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace Commons.ExceptionHandlers;

public sealed class ValidationExceptionHandler(ResxLocalizer localizer) : IExceptionHandler
{
  public async ValueTask<bool> TryHandleAsync(
    HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
  {
    if (exception is not ValidationException validationException)
    {
      return false;
    }

    var errors = validationException.Errors
      .GroupBy(failure => ToSnakeCasePath(failure.PropertyName), StringComparer.Ordinal)
      .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray());
    var problem = new HttpValidationProblemDetails(errors)
    {
      Status = StatusCodes.Status400BadRequest,
      Title = localizer[CommonMessages.ValidationErrorTitle],
      Detail = localizer[CommonMessages.ValidationErrorDetail]
    };

    await httpContext.WriteProblemAsync(problem, cancellationToken).ConfigureAwait(false);
    return true;
  }

  private static string ToSnakeCasePath(string propertyPath) =>
    string.Join('.', propertyPath.Split('.').Select(JsonNamingPolicy.SnakeCaseLower.ConvertName));
}
