using System.Text.Json;
using System.Text.Json.Serialization;
using Commons.I18n;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Commons.EndPoints;

public sealed record PaginationDTO
{
  public const string HeaderName = "X-Pagination";

  private const string PagePropertyName = "page";
  private const string PageSizePropertyName = "page_size";

  [JsonPropertyName(PagePropertyName)]
  public int Page { get; init; } = 1;

  [JsonPropertyName(PageSizePropertyName)]
  public int PageSize { get; init; } = 10;

  [JsonPropertyName("total_count")]
  [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
  public int? TotalCount { get; init; }

  [JsonPropertyName("total_pages")]
  [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
  public int? TotalPages { get; init; }

  public PaginationDTO WithTotal(int totalCount) => this with
  {
    TotalCount = totalCount,
    TotalPages = (int)Math.Ceiling(totalCount / (double)PageSize)
  };

  public static async ValueTask<PaginationDTO?> BindAsync(HttpContext context)
  {
    var header = context.Request.Headers[HeaderName].ToString();
    return string.IsNullOrWhiteSpace(header)
      ? new PaginationDTO()
      : Parse(header, context.RequestServices.GetRequiredService<ResxLocalizer>());
  }

  private static PaginationDTO Parse(string header, ResxLocalizer localizer)
  {
    using var document = ParseObject(header, localizer);
    var defaults = new PaginationDTO();
    var failures = new List<ValidationFailure>();
    var pagination = new PaginationDTO
    {
      Page = ReadInteger(PagePropertyName, nameof(Page), defaults.Page),
      PageSize = ReadInteger(PageSizePropertyName, nameof(PageSize), defaults.PageSize)
    };

    return failures.Count == 0 ? pagination : throw new ValidationException(failures);

    int ReadInteger(string jsonName, string propertyName, int defaultValue)
    {
      if (!document.RootElement.TryGetProperty(jsonName, out var element) || element.ValueKind == JsonValueKind.Null)
      {
        return defaultValue;
      }

      if (element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out var value))
      {
        return value;
      }

      failures.Add(new ValidationFailure($"Pagination.{propertyName}", localizer[CommonMessages.IntegerRequired]));
      return defaultValue;
    }
  }

  private static JsonDocument ParseObject(string header, ResxLocalizer localizer)
  {
    try
    {
      var document = JsonDocument.Parse(header);
      if (document.RootElement.ValueKind == JsonValueKind.Object)
      {
        return document;
      }

      document.Dispose();
    }
    catch (JsonException)
    {
      // Se informa abajo como error de validación, igual que un JSON que no es un objeto.
    }

    throw new ValidationException(
      [new ValidationFailure("Pagination", localizer[CommonMessages.PaginationMalformed])]);
  }
}
