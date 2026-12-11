using Addresses.Application.Resources;
using Addresses.Domain.Repositories;
using Commons.ExceptionHandlers;
using Commons.Mediator;

namespace Addresses.Application.AddressManagement.GetAddressById;

public sealed class GetAddressByIdQueryHandler(IAddressRepository repository)
  : IQueryHandler<GetAddressByIdQuery, AddressDTO>
{
  public async Task<AddressDTO> HandleAsync(GetAddressByIdQuery query, CancellationToken cancellationToken)
  {
    var hierarchy = await repository.GetHierarchyAsync(query.Id, cancellationToken).ConfigureAwait(false)
      ?? throw new NotFoundException(AddressesMessages.AddressNotFound);

    if (hierarchy is not
      {
        SettlementId: { } settlementId,
        SettlementTypeId: { } settlementTypeId,
        LocalityId: { } localityId,
        MunicipalityId: { } municipalityId,
        StateId: { } stateId,
        CountryId: { } countryId
      })
    {
      throw new InconsistentDataException($"The hierarchy of address {query.Id} is incomplete.");
    }

    var address = hierarchy.Address;
    return new AddressDTO
    {
      Id = address.Id,
      CountryId = countryId,
      StateId = stateId,
      MunicipalityId = municipalityId,
      LocalityId = localityId,
      SettlementId = settlementId,
      SettlementTypeId = settlementTypeId,
      StreetId = address.StreetId,
      StreetAId = address.StreetAId,
      StreetBId = address.StreetBId,
      ZipCode = address.ZipCode,
      InternalNumber = address.InternalNumber,
      ExternalNumber = address.ExternalNumber,
      Indications = address.Indications
    };
  }
}
