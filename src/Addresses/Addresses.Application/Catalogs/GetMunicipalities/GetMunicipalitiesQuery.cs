using System.ComponentModel;
using Addresses.Application.Resources;
using Microsoft.AspNetCore.Mvc;

namespace Addresses.Application.Catalogs.GetMunicipalities;

public sealed record GetMunicipalitiesQuery : PagedCatalogQuery<CatalogItemDTO>
{
  [FromQuery(Name = "state_id")]
  [Description(AddressesMessages.StateIdDescription)]
  public string? StateId { get; init; }
}
