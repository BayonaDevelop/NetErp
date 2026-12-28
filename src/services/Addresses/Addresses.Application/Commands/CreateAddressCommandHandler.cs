using Addresses.Application.Common;
using Addresses.Application.Dto.Requests;
using Addresses.Application.Dto.Responses;
using Addresses.Domain.Entities;
using Addresses.Domain.Repositories;
using Commons.Mediator;

namespace Addresses.Application.Commands;

public sealed class CreateAddressCommandHandler(IAddressRepository repository)
  : ICommandHandler<CreateAddressCommand, CreateAddressResult>
{
  public async Task<CreateAddressResult> HandleAsync(
    CreateAddressCommand command, CancellationToken cancellationToken)
  {
    var resolver = new StreetResolver(repository);
    var address = await BuildAddressAsync(command.Address, resolver, cancellationToken).ConfigureAwait(false);

    if (!resolver.HasNewStreets)
    {
      var identical = await FindIdenticalAsync(address, cancellationToken).ConfigureAwait(false);
      if (identical is not null)
      {
        return new CreateAddressResult(identical.Id, IsNew: false);
      }
    }

    await repository.AddAsync(address, cancellationToken).ConfigureAwait(false);
    return new CreateAddressResult(address.Id, IsNew: true);
  }

  private static async Task<Address> BuildAddressAsync(
    CreateAddressDTO request, StreetResolver resolver, CancellationToken cancellationToken)
  {
    var street = await resolver
      .ResolveMainAsync(request.Street!, request.ZipCode, cancellationToken)
      .ConfigureAwait(false);
    var streetA = await resolver.ResolveReferenceAsync(request.StreetA, cancellationToken).ConfigureAwait(false);
    var streetB = await resolver.ResolveReferenceAsync(request.StreetB, cancellationToken).ConfigureAwait(false);
    return new Address
    {
      StreetId = street.Id,
      Street = street,
      StreetAId = streetA?.Id,
      StreetA = streetA,
      StreetBId = streetB?.Id,
      StreetB = streetB,
      ZipCode = request.ZipCode,
      InternalNumber = request.InternalNumber,
      ExternalNumber = request.ExternalNumber,
      Indications = request.Indications
    };
  }

  private async Task<Address?> FindIdenticalAsync(Address address, CancellationToken cancellationToken)
  {
    var candidates = await repository.FindSimilarAsync(address, cancellationToken).ConfigureAwait(false);
    return candidates.FirstOrDefault(candidate =>
      AreIdentical(candidate.ZipCode, address.ZipCode)
      && AreIdentical(candidate.InternalNumber, address.InternalNumber)
      && AreIdentical(candidate.ExternalNumber, address.ExternalNumber)
      && AreIdentical(candidate.Indications, address.Indications));
  }

  private static bool AreIdentical(string? stored, string? requested) =>
    string.Compare(stored.TrimToNull(), requested, StringComparison.Ordinal) == 0;
}
