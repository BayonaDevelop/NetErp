using Commons.Mediator;

namespace Addresses.Application.AddressManagement.GetAddressById;

public sealed record GetAddressByIdQuery(long Id) : IQuery<AddressDTO>;
