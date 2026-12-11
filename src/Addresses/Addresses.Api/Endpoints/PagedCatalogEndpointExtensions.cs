using Addresses.Application.Catalogs;
using Commons.EndPoints;
using Commons.Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Addresses.Api.Endpoints;

internal static class PagedCatalogEndpointExtensions
{
  public static RouteHandlerBuilder MapPagedCatalog<TQuery, TItem>(this IEndpointRouteBuilder routes, string pattern)
    where TQuery : PagedCatalogQuery<TItem> =>
    routes.MapGet(pattern, HandleAsync<TQuery, TItem>)
      .WithTags(EndpointTags.Catalogs)
      .AddEndpointFilter<ValidationFilter<TQuery>>()
      .ProducesValidationProblem()
      .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
      .WithPaginationDocumentation();

  private static async Task<Ok<IReadOnlyList<TItem>>> HandleAsync<TQuery, TItem>(
    [AsParameters] TQuery query, IMediator mediator, HttpResponse response, CancellationToken cancellationToken)
    where TQuery : PagedCatalogQuery<TItem>
  {
    var page = await mediator.QueryAsync(query, cancellationToken).ConfigureAwait(false);
    response.WritePagination(query.Pagination, page.TotalCount);
    return TypedResults.Ok(page.Items);
  }
}
