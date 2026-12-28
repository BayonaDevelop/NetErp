using Addresses.Application.Dto.Responses;
using Addresses.Application.Resources;
using Addresses.Domain.Repositories;
using Commons.ExceptionHandlers;
using Commons.Mediator;

namespace Addresses.Application.Queries;

public sealed class GetAddressByIdQueryHandler(IAddressRepository repository)
  : IQueryHandler<GetAddressByIdQuery, AddressDTO>
{
  public async Task<AddressDTO> HandleAsync(GetAddressByIdQuery query, CancellationToken cancellationToken)
  {
    var hierarchy = await repository.GetHierarchyAsync(query.Id, cancellationToken).ConfigureAwait(false)
      ?? throw new NotFoundException(AddressesMessages.AddressNotFound);

    var address = hierarchy.Address;
    if (hierarchy is not
      {
        StreetName: { } streetName,
        SettlementId: { } settlementId,
        SettlementName: { } settlementName,
        SettlementTypeId: { } settlementTypeId,
        LocalityId: { } localityId,
        MunicipalityId: { } municipalityId,
        StateId: { } stateId,
        CountryId: { } countryId
      })
    {
      throw new InconsistentDataException($"The hierarchy of address {query.Id} is incomplete.");
    }

    return new AddressDTO
    {
      Id = address.Id,
      CountryId = countryId,
      StateId = stateId,
      MunicipalityId = municipalityId,
      LocalityId = localityId,
      SettlementId = settlementId,
      SettlementName = settlementName,
      SettlementTypeId = settlementTypeId,
      SettlementTypeName = hierarchy.SettlementTypeName,
      StreetId = address.StreetId,
      StreetName = streetName,
      StreetAId = address.StreetAId,
      StreetAName = hierarchy.StreetAName,
      StreetBId = address.StreetBId,
      StreetBName = hierarchy.StreetBName,
      ZipCode = address.ZipCode,
      InternalNumber = address.InternalNumber,
      ExternalNumber = address.ExternalNumber,
      Indications = address.Indications
    };
  }
}
