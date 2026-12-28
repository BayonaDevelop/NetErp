using Addresses.Application.Dto.Responses;
using Addresses.Application.Queries;
using Commons.EndPoints;
using FluentValidation;

namespace Addresses.Application.Validators;

public sealed class GetCountriesQueryValidator(IValidator<PaginationDTO> paginationValidator)
  : PagedCatalogQueryValidator<GetCountriesQuery, CountryDTO>(paginationValidator);
