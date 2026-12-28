using Commons.EndPoints;
using FluentValidation;

namespace Addresses.Application.Catalogs.GetCountries;

public sealed class GetCountriesQueryValidator(IValidator<PaginationDTO> paginationValidator)
  : PagedCatalogQueryValidator<GetCountriesQuery, CountryDTO>(paginationValidator);
