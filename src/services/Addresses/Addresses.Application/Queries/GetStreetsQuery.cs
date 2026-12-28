using System.ComponentModel;
using Addresses.Application.Dto.Responses;
using Addresses.Application.Resources;
using Microsoft.AspNetCore.Mvc;

namespace Addresses.Application.Queries;

public sealed record GetStreetsQuery : PagedCatalogQuery<CatalogItemDTO>
{
  [FromQuery(Name = "settlement_id")]
  [Description(AddressesMessages.SettlementIdDescription)]
  public string? SettlementId { get; init; }
}
