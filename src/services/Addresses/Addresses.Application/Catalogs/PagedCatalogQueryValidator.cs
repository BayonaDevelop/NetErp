using Commons.EndPoints;
using FluentValidation;

namespace Addresses.Application.Catalogs;

public abstract class PagedCatalogQueryValidator<TQuery, TItem> : AbstractValidator<TQuery>
  where TQuery : PagedCatalogQuery<TItem>
{
  protected PagedCatalogQueryValidator(IValidator<PaginationDTO> paginationValidator)
  {
    RuleFor(query => query.Pagination).SetValidator(paginationValidator);
  }
}
