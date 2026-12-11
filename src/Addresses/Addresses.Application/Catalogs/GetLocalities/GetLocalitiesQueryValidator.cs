using Addresses.Application.Resources;
using Commons.EndPoints;
using Commons.I18n;
using FluentValidation;

namespace Addresses.Application.Catalogs.GetLocalities;

public sealed class GetLocalitiesQueryValidator : PagedCatalogQueryValidator<GetLocalitiesQuery, CatalogItemDTO>
{
  public GetLocalitiesQueryValidator(IValidator<PaginationDTO> paginationValidator, ResxLocalizer localizer)
    : base(paginationValidator)
  {
    RuleFor(query => query.MunicipalityId)
      .MustBeIdentifier<GetLocalitiesQuery, long>(localizer, AddressesMessages.MunicipalityIdRequired);
  }
}
