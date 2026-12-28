using System.ComponentModel;
using Addresses.Application.Dto.Responses;
using Addresses.Application.Resources;
using Microsoft.AspNetCore.Mvc;

namespace Addresses.Application.Queries;

public sealed record GetSettlementsQuery : PagedCatalogQuery<CatalogItemDTO>
{
  [FromQuery(Name = "locality_id")]
  [Description(AddressesMessages.LocalityIdDescription)]
  public string? LocalityId { get; init; }
}
