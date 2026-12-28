using Addresses.Application.Common;
using Addresses.Application.Dto.Responses;
using Addresses.Application.Queries;
using Addresses.Application.Resources;
using Commons.EndPoints;
using Commons.I18n;
using FluentValidation;

namespace Addresses.Application.Validators;

public sealed class GetMunicipalitiesQueryValidator : PagedCatalogQueryValidator<GetMunicipalitiesQuery, CatalogItemDTO>
{
  public GetMunicipalitiesQueryValidator(IValidator<PaginationDTO> paginationValidator, ResxLocalizer localizer)
    : base(paginationValidator)
  {
    RuleFor(query => query.StateId)
      .MustBeIdentifier<GetMunicipalitiesQuery, long>(localizer, AddressesMessages.StateIdRequired);
  }
}
