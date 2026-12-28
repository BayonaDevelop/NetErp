using Addresses.Application.Dto.Responses;
using Commons.Mediator;

namespace Addresses.Application.Queries;

public sealed record GetAddressByIdQuery(long Id) : IQuery<AddressDTO>;
