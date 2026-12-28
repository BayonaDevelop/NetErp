using System.ComponentModel;
using Addresses.Application.Dto.Responses;
using Addresses.Application.Resources;
using Commons.Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Addresses.Application.Queries;

public sealed record GetSettlementTypesQuery : IQuery<IReadOnlyList<CatalogItemDTO>>
{
  [FromQuery(Name = "name")]
  [Description(AddressesMessages.NameDescription)]
  public string? Name { get; init; }
}
