using System.Net;
using System.Text.Json;

namespace Identity.Test.Integration;

public sealed record ApiResponse(HttpStatusCode Status, JsonElement Body, string? Pagination, string? Location)
{
  public string Title => Body.GetProperty("title").GetString()!;

  public string Detail => Body.GetProperty("detail").GetString()!;

  public string[] ErrorKeys =>
    Body.ValueKind == JsonValueKind.Object && Body.TryGetProperty("errors", out var errors)
      ? [.. errors.EnumerateObject().Select(error => error.Name)]
      : [];

  public string[] Errors(string key) =>
    [.. Body.GetProperty("errors").GetProperty(key).EnumerateArray().Select(error => error.GetString()!)];

  public string Text(string property) => Body.GetProperty(property).GetString()!;

  public int ReadPagination(string property)
  {
    using var document = JsonDocument.Parse(Pagination!);
    return document.RootElement.GetProperty(property).GetInt32();
  }
}
