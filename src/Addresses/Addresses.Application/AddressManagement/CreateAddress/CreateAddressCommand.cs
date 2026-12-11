using Commons.Mediator;

namespace Addresses.Application.AddressManagement.CreateAddress;

public sealed record CreateAddressCommand(CreateAddressDTO Address) : ICommand<CreateAddressResult>;

public sealed record CreateAddressResult(long Id, bool IsNew);
