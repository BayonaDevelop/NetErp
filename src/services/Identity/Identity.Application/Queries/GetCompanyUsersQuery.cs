using System.ComponentModel;
using Commons.EndPoints;
using Commons.Mediator;
using Identity.Application.Dto.Responses;
using Identity.Application.Resources;
using Microsoft.AspNetCore.Mvc;

namespace Identity.Application.Queries;

public sealed record GetCompanyUsersQuery : IQuery<CompanyUsersPageDTO>
{
  [FromQuery(Name = "company_id")]
  [Description(IdentityMessages.CompanyIdDescription)]
  public string? CompanyId { get; init; }

  public PaginationDTO Pagination { get; init; } = new();
}
