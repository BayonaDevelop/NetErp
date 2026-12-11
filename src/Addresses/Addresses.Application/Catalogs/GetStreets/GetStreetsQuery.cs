using System.ComponentModel;
using Addresses.Application.Resources;
using Microsoft.AspNetCore.Mvc;

namespace Addresses.Application.Catalogs.GetStreets;

public sealed record GetStreetsQuery : PagedCatalogQuery<CatalogItemDTO>
{
  [FromQuery(Name = "settlement_id")]
  [Description(AddressesMessages.SettlementIdDescription)]
  public string? SettlementId { get; init; }
}
