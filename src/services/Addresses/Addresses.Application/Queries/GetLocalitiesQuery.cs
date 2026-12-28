using System.ComponentModel;
using Addresses.Application.Dto.Responses;
using Addresses.Application.Resources;
using Microsoft.AspNetCore.Mvc;

namespace Addresses.Application.Queries;

public sealed record GetLocalitiesQuery : PagedCatalogQuery<CatalogItemDTO>
{
  [FromQuery(Name = "municipality_id")]
  [Description(AddressesMessages.MunicipalityIdDescription)]
  public string? MunicipalityId { get; init; }
}
