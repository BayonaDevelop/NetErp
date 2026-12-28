using System.ComponentModel;
using Addresses.Application.Resources;
using Commons.Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Addresses.Application.Catalogs.GetSettlementTypes;

public sealed record GetSettlementTypesQuery : IQuery<IReadOnlyList<CatalogItemDTO>>
{
  [FromQuery(Name = "name")]
  [Description(AddressesMessages.NameDescription)]
  public string? Name { get; init; }
}
