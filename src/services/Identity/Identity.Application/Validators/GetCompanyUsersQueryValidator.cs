using System.Globalization;
using System.Numerics;
using Commons.EndPoints;
using Commons.I18n;
using FluentValidation;
using Identity.Application.Queries;
using Identity.Application.Resources;

namespace Identity.Application.Validators;

public sealed class GetCompanyUsersQueryValidator : AbstractValidator<GetCompanyUsersQuery>
{
  public GetCompanyUsersQueryValidator(IValidator<PaginationDTO> paginationValidator, ResxLocalizer localizer)
  {
    RuleFor(query => query.CompanyId)
      .Cascade(CascadeMode.Stop)
      .NotEmpty()
      .WithMessage(_ => localizer[IdentityMessages.CompanyIdRequired])
      .Must(text => BigInteger.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
      .WithMessage(_ => localizer[IdentityMessages.CompanyIdNotNumeric])
      .Must(text => long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
      .WithMessage(_ => localizer[IdentityMessages.CompanyIdOutOfRange])
      .Must(text => ParseCompanyId(text) > 0)
      .WithMessage(_ => localizer[IdentityMessages.CompanyIdNotPositive]);
    RuleFor(query => query.Pagination).SetValidator(paginationValidator);
  }

  public static long ParseCompanyId(string? validatedText) =>
    long.Parse(validatedText!, NumberStyles.Integer, CultureInfo.InvariantCulture);
}
