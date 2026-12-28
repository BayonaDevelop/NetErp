using Addresses.Application.Dto.Requests;
using Addresses.Application.Dto.Responses;
using Commons.Mediator;

namespace Addresses.Application.Commands;

public sealed record CreateAddressCommand(CreateAddressDTO Address) : ICommand<CreateAddressResult>;
