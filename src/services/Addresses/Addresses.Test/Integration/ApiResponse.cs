using System.Net;
using System.Text.Json;

namespace Addresses.Test.Integration;

public sealed record ApiResponse(HttpStatusCode Status, JsonElement Body, string? Pagination, string? Location)
{
  public string[] Names => [.. Body.EnumerateArray().Select(item => item.GetProperty("name").GetString()!)];

  public string Title => Body.GetProperty("title").GetString()!;

  public string Detail => Body.GetProperty("detail").GetString()!;

  public string[] ErrorKeys =>
    Body.TryGetProperty("errors", out var errors) ? [.. errors.EnumerateObject().Select(error => error.Name)] : [];

  public int ReadPagination(string property)
  {
    using var document = JsonDocument.Parse(Pagination!);
    return document.RootElement.GetProperty(property).GetInt32();
  }
}
