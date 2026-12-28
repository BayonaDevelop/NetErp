using Addresses.Application.Resources;
using Commons.EndPoints;
using Commons.I18n;
using FluentValidation;

namespace Addresses.Application.Catalogs.GetStates;

public sealed class GetStatesQueryValidator : PagedCatalogQueryValidator<GetStatesQuery, StateDTO>
{
  public GetStatesQueryValidator(IValidator<PaginationDTO> paginationValidator, ResxLocalizer localizer)
    : base(paginationValidator)
  {
    RuleFor(query => query.CountryId)
      .MustBeIdentifier<GetStatesQuery, int>(localizer, AddressesMessages.CountryIdRequired);
  }
}
