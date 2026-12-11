using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace Commons.EndPoints;

public static class PaginationResponseExtensions
{
  public static void WritePagination(this HttpResponse response, PaginationDTO pagination, int totalCount)
  {
    response.Headers[PaginationDTO.HeaderName] = JsonSerializer.Serialize(pagination.WithTotal(totalCount));
  }
}
