using System.Net;
using System.Text.Json;

namespace Company.Test.Integration;

public sealed record ApiResponse(HttpStatusCode Status, JsonElement Body)
{
  public string Title => Body.GetProperty("title").GetString()!;

  public string[] ErrorKeys =>
    Body.ValueKind == JsonValueKind.Object && Body.TryGetProperty("errors", out var errors)
      ? [.. errors.EnumerateObject().Select(error => error.Name)]
      : [];

  public string[] Errors(string key) =>
    [.. Body.GetProperty("errors").GetProperty(key).EnumerateArray().Select(error => error.GetString()!)];
}
