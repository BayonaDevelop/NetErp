using System.ComponentModel;
using Addresses.Application.Resources;
using Microsoft.AspNetCore.Mvc;

namespace Addresses.Application.Catalogs.GetLocalities;

public sealed record GetLocalitiesQuery : PagedCatalogQuery<CatalogItemDTO>
{
  [FromQuery(Name = "municipality_id")]
  [Description(AddressesMessages.MunicipalityIdDescription)]
  public string? MunicipalityId { get; init; }
}
