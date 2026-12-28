using System.ComponentModel;
using Addresses.Application.Dto.Responses;
using Addresses.Application.Resources;
using Microsoft.AspNetCore.Mvc;

namespace Addresses.Application.Queries;

public sealed record GetStatesQuery : PagedCatalogQuery<StateDTO>
{
  [FromQuery(Name = "country_id")]
  [Description(AddressesMessages.CountryIdDescription)]
  public string? CountryId { get; init; }
}
