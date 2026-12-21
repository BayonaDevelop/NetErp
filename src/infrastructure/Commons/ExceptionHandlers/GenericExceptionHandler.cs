using Commons.I18n;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Commons.ExceptionHandlers;

public sealed class GenericExceptionHandler(ResxLocalizer localizer, ILogger<GenericExceptionHandler> logger)
  : IExceptionHandler
{
  public async ValueTask<bool> TryHandleAsync(
    HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
  {
    var (status, titleKey, detailKey) = Describe(exception);
    if (status >= StatusCodes.Status500InternalServerError)
    {
      logger.LogError(exception, "Request failed with status {Status}", status);
    }

    var problem = new ProblemDetails
    {
      Status = status,
      Title = localizer[titleKey],
      Detail = localizer[detailKey]
    };

    await httpContext.WriteProblemAsync(problem, cancellationToken).ConfigureAwait(false);
    return true;
  }

  private static (int Status, string TitleKey, string DetailKey) Describe(Exception exception) => exception switch
  {
    BadHttpRequestException =>
      (StatusCodes.Status400BadRequest, CommonMessages.BadRequestTitle, CommonMessages.BadRequestDetail),
    NotFoundException notFound =>
      (StatusCodes.Status404NotFound, CommonMessages.NotFoundTitle, notFound.MessageKey),
    UnauthorizedException unauthorized =>
      (StatusCodes.Status401Unauthorized, CommonMessages.UnauthorizedTitle, unauthorized.MessageKey),
    TooManyRequestsException tooManyRequests =>
      (StatusCodes.Status429TooManyRequests, CommonMessages.TooManyRequestsTitle, tooManyRequests.MessageKey),
    InconsistentDataException =>
      (StatusCodes.Status500InternalServerError,
        CommonMessages.InconsistentDataTitle, CommonMessages.InconsistentDataDetail),
    ServiceUnavailableException =>
      (StatusCodes.Status503ServiceUnavailable,
        CommonMessages.ServiceUnavailableTitle, CommonMessages.ServiceUnavailableDetail),
    _ =>
      (StatusCodes.Status500InternalServerError,
        CommonMessages.UnexpectedErrorTitle, CommonMessages.UnexpectedErrorDetail)
  };
}
