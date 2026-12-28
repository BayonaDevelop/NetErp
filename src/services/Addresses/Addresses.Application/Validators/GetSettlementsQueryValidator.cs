using Addresses.Application.Resources;
using Commons.EndPoints;
using Commons.I18n;
using FluentValidation;

namespace Addresses.Application.Catalogs.GetSettlements;

public sealed class GetSettlementsQueryValidator : PagedCatalogQueryValidator<GetSettlementsQuery, CatalogItemDTO>
{
  public GetSettlementsQueryValidator(IValidator<PaginationDTO> paginationValidator, ResxLocalizer localizer)
    : base(paginationValidator)
  {
    RuleFor(query => query.LocalityId)
      .MustBeIdentifier<GetSettlementsQuery, long>(localizer, AddressesMessages.LocalityIdRequired);
  }
}
