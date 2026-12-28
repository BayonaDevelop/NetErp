using Addresses.Application.Dto.Responses;

namespace Addresses.Application.Queries;

public sealed record GetCountriesQuery : PagedCatalogQuery<CountryDTO>;
