using Addresses.Application.AddressManagement.CreateAddress;
using Commons.Mediator;

namespace Addresses.Application.AddressManagement.Registration;

public sealed record RegisterAddressCommand(Guid SagaId, CreateAddressDTO Address) : ICommand<long>;
