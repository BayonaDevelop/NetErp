using Addresses.Application.AddressManagement.CreateAddress;
using Addresses.Domain.Entities;

namespace Addresses.Test.Unit;

[TestFixture]
public sealed class CreateAddressCommandHandlerTests
{
  private const long LocalityId = 35;
  private const string ZipCode = "44160";

  private InMemoryAddressRepository _repository = null!;

  [SetUp]
  public void CreateRepository()
  {
    _repository = new InMemoryAddressRepository();
    _repository.Settlements.Add(new Settlement { Id = 1, Name = "Americana", LocalityId = LocalityId, ZipCode = ZipCode });
    _repository.Streets.Add(new Street { Id = 10, Name = "Av. Juárez", SettlementId = 1 });
  }

  [Test]
  public async Task ResolvesTheStreetsInOrderAsync()
  {
    var address = CreateAddress(CreateStreet("A", "Uno"), CreateStreet("B", "Dos"), CreateStreet("C", "Tres"));

    await HandleAsync(address, CancellationToken.None).ConfigureAwait(false);

    Assert.That(_repository.RequestedSettlements, Is.EqualTo(["Uno", "Dos", "Tres"]));
  }

  [Test]
  public async Task ReusesWhatTheSameRequestCreatesAsync()
  {
    var address = CreateAddress(
      CreateStreet("Roble", "Nueva"), CreateStreet("ROBLE", "nueva"), CreateStreet("Pino", "NUEVA"));

    var result = await HandleAsync(address, CancellationToken.None).ConfigureAwait(false);

    var added = _repository.Added!;
    Assert.Multiple(() =>
    {
      Assert.That(result, Is.EqualTo(new CreateAddressResult(InMemoryAddressRepository.NewAddressId, true)));
      Assert.That(added.StreetA, Is.SameAs(added.Street));
      Assert.That(added.StreetB, Is.Not.SameAs(added.Street));
      Assert.That(added.StreetB!.Settlement, Is.SameAs(added.Street.Settlement));
      Assert.That(added.Street.Settlement.ZipCode, Is.EqualTo(ZipCode));
    });
  }

  [Test]
  public async Task DoesNotLookForIdenticalAddressesWhenAStreetIsNewAsync()
  {
    await HandleAsync(CreateAddress(CreateStreet("Roble", "Americana")), CancellationToken.None).ConfigureAwait(false);

    Assert.That(_repository.SimilarSearches, Is.Zero);
  }

  [Test]
  public async Task ReturnsTheIdenticalAddressWithoutSavingAsync()
  {
    _repository.Addresses.Add(new Address { Id = 6, StreetId = 10, ZipCode = ZipCode, InternalNumber = "4b" });
    _repository.Addresses.Add(new Address { Id = 7, StreetId = 10, ZipCode = ZipCode, InternalNumber = "4B " });
    var address = CreateAddress(CreateStreet("Av. Juárez", "Americana")) with { InternalNumber = "4B" };

    var result = await HandleAsync(address, CancellationToken.None).ConfigureAwait(false);

    Assert.That(result, Is.EqualTo(new CreateAddressResult(7, false)));
    Assert.That(_repository.Added, Is.Null);
  }

  private async Task<CreateAddressResult> HandleAsync(CreateAddressDTO address, CancellationToken cancellationToken) =>
    await new CreateAddressCommandHandler(_repository)
      .HandleAsync(new CreateAddressCommand(address), cancellationToken)
      .ConfigureAwait(false);

  private static CreateAddressDTO CreateAddress(
    AddressStreetDTO street, AddressStreetDTO? streetA = null, AddressStreetDTO? streetB = null) =>
    new() { ZipCode = ZipCode, Street = street, StreetA = streetA, StreetB = streetB };

  private static AddressStreetDTO CreateStreet(string name, string settlementName) =>
    new() { Name = name, SettlementName = settlementName, SettlementTypeId = 1, LocalityId = LocalityId };
}
