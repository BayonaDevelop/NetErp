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

  public string? FirstError(string key) =>
    Body.GetProperty("errors").GetProperty(key)[0].GetString();

  public string? Text(string property) => Body.GetProperty(property).GetString();

  public long? Number(string property)
  {
    var value = Body.GetProperty(property);
    return value.ValueKind == JsonValueKind.Null ? null : value.GetInt64();
  }

  public int ReadPagination(string property)
  {
    using var document = JsonDocument.Parse(Pagination!);
    return document.RootElement.GetProperty(property).GetInt32();
  }
}
