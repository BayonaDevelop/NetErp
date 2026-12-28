using Addresses.Application.Queries;
using Commons.EndPoints;
using FluentValidation;

namespace Addresses.Application.Validators;

public abstract class PagedCatalogQueryValidator<TQuery, TItem> : AbstractValidator<TQuery>
  where TQuery : PagedCatalogQuery<TItem>
{
  protected PagedCatalogQueryValidator(IValidator<PaginationDTO> paginationValidator)
  {
    RuleFor(query => query.Pagination).SetValidator(paginationValidator);
  }
}
