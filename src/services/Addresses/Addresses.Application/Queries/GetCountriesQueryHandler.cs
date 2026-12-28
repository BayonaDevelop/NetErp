using Addresses.Application.Dto.Responses;
using Addresses.Domain.Repositories;
using Commons.Mediator;

namespace Addresses.Application.Queries;

public sealed class GetCountriesQueryHandler(ICatalogRepository repository)
  : IQueryHandler<GetCountriesQuery, PagedResult<CountryDTO>>
{
  public async Task<PagedResult<CountryDTO>> HandleAsync(
    GetCountriesQuery query, CancellationToken cancellationToken)
  {
    var countries = await repository.SearchCountriesAsync(query.ToSearch(), cancellationToken).ConfigureAwait(false);
    return countries.Map(country => new CountryDTO(country.Id, country.Name, country.Flag));
  }
}
