using System.ComponentModel;
using Addresses.Application.Common;
using Addresses.Application.Resources;
using Addresses.Domain.Repositories;
using Commons.EndPoints;
using Commons.Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Addresses.Application.Queries;

public abstract record PagedCatalogQuery<TItem> : IQuery<PagedResult<TItem>>
{
  [FromQuery(Name = "name")]
  [Description(AddressesMessages.NameDescription)]
  public string? Name { get; init; }

  public PaginationDTO Pagination { get; init; } = new();

  internal CatalogSearch ToSearch() => new(Name.TrimToNull(), Pagination.Page, Pagination.PageSize);
}
