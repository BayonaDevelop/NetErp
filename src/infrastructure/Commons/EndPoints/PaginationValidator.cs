using Commons.I18n;
using FluentValidation;

namespace Commons.EndPoints;

public sealed class PaginationValidator : AbstractValidator<PaginationDTO>
{
  public const int MaximumPageSize = 100;

  public PaginationValidator(ResxLocalizer localizer)
  {
    RuleFor(pagination => pagination.Page)
      .GreaterThanOrEqualTo(1)
      .WithMessage(_ => localizer[CommonMessages.PageOutOfRange]);
    RuleFor(pagination => pagination.PageSize)
      .InclusiveBetween(1, MaximumPageSize)
      .WithMessage(_ => localizer[CommonMessages.PageSizeOutOfRange]);
  }
}
