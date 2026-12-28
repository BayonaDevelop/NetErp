using Addresses.Application.Dto.Requests;
using Commons.Mediator;

namespace Addresses.Application.Commands;

public sealed record RegisterAddressCommand(Guid SagaId, CreateAddressDTO Address) : ICommand<long>;
