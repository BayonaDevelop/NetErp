using System.ComponentModel;
using Addresses.Application.Resources;
using Microsoft.AspNetCore.Mvc;

namespace Addresses.Application.Catalogs.GetStates;

public sealed record GetStatesQuery : PagedCatalogQuery<StateDTO>
{
  [FromQuery(Name = "country_id")]
  [Description(AddressesMessages.CountryIdDescription)]
  public string? CountryId { get; init; }
}
