using Addresses.Application.Resources;
using Commons.EndPoints;
using Commons.I18n;
using FluentValidation;

namespace Addresses.Application.Catalogs.GetStreets;

public sealed class GetStreetsQueryValidator : PagedCatalogQueryValidator<GetStreetsQuery, CatalogItemDTO>
{
  public GetStreetsQueryValidator(IValidator<PaginationDTO> paginationValidator, ResxLocalizer localizer)
    : base(paginationValidator)
  {
    RuleFor(query => query.SettlementId)
      .MustBeIdentifier<GetStreetsQuery, long>(localizer, AddressesMessages.SettlementIdRequired);
  }
}
