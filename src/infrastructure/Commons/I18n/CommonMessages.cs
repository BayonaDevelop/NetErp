using System.Resources;

namespace Commons.I18n;

public static class CommonMessages
{
  public const string ValidationErrorTitle = nameof(ValidationErrorTitle);
  public const string ValidationErrorDetail = nameof(ValidationErrorDetail);
  public const string BadRequestTitle = nameof(BadRequestTitle);
  public const string BadRequestDetail = nameof(BadRequestDetail);
  public const string NotFoundTitle = nameof(NotFoundTitle);
  public const string UnauthorizedTitle = nameof(UnauthorizedTitle);
  public const string UnauthorizedDetail = nameof(UnauthorizedDetail);
  public const string TooManyRequestsTitle = nameof(TooManyRequestsTitle);
  public const string TooManyRequestsDetail = nameof(TooManyRequestsDetail);
  public const string InconsistentDataTitle = nameof(InconsistentDataTitle);
  public const string InconsistentDataDetail = nameof(InconsistentDataDetail);
  public const string ServiceUnavailableTitle = nameof(ServiceUnavailableTitle);
  public const string ServiceUnavailableDetail = nameof(ServiceUnavailableDetail);
  public const string UnexpectedErrorTitle = nameof(UnexpectedErrorTitle);
  public const string UnexpectedErrorDetail = nameof(UnexpectedErrorDetail);
  public const string PageOutOfRange = nameof(PageOutOfRange);
  public const string PageSizeOutOfRange = nameof(PageSizeOutOfRange);
  public const string IntegerRequired = nameof(IntegerRequired);
  public const string PaginationMalformed = nameof(PaginationMalformed);
  public const string ConnectionStringMissing = nameof(ConnectionStringMissing);
  public const string MessagingProviderInvalid = nameof(MessagingProviderInvalid);
  public const string ServiceBusConnectionStringMissing = nameof(ServiceBusConnectionStringMissing);
  public const string AcceptLanguageDescription = nameof(AcceptLanguageDescription);
  public const string PaginationRequestDescription = nameof(PaginationRequestDescription);
  public const string PaginationResponseDescription = nameof(PaginationResponseDescription);
  public const string HealthSummary = nameof(HealthSummary);
  public const string HealthDescription = nameof(HealthDescription);

  public static ResourceManager Resources { get; } =
    new("Commons.Resources.CommonMessages", typeof(CommonMessages).Assembly);
}
