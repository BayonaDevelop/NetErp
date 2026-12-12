using Addresses.Application.Resources;
using Commons.EndPoints;
using Commons.I18n;
using FluentValidation;

namespace Addresses.Application.Catalogs.GetMunicipalities;

public sealed class GetMunicipalitiesQueryValidator : PagedCatalogQueryValidator<GetMunicipalitiesQuery, CatalogItemDTO>
{
  public GetMunicipalitiesQueryValidator(IValidator<PaginationDTO> paginationValidator, ResxLocalizer localizer)
    : base(paginationValidator)
  {
    RuleFor(query => query.StateId)
      .MustBeIdentifier<GetMunicipalitiesQuery, long>(localizer, AddressesMessages.StateIdRequired);
  }
}
