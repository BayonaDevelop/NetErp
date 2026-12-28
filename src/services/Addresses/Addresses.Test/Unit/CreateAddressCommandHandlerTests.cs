using Addresses.Application.Commands;
using Addresses.Application.Dto.Requests;
using Addresses.Application.Dto.Responses;
using Addresses.Domain.Entities;

namespace Addresses.Test.Unit;

[TestFixture]
[Category("HU8")]
public sealed class CreateAddressCommandHandlerTests
{
  private const long LocalityId = 35;
  private const long ExistingStreetId = 10;
  private const string ZipCode = "44160";
  private const string ExistingStreet = "Av. Juárez";
  private const string ExistingSettlement = "Americana";

  private InMemoryAddressRepository _repository = null!;

  [SetUp]
  public void CreateRepository()
  {
    _repository = new InMemoryAddressRepository();
    _repository.Settlements.Add(
      new Settlement { Id = 1, Name = ExistingSettlement, LocalityId = LocalityId, ZipCode = ZipCode });
    _repository.Streets.Add(new Street { Id = ExistingStreetId, Name = ExistingStreet, SettlementId = 1 });
  }

  [Test]
  public async Task ResolvesTheMainStreetThenAThenBAsync()
  {
    await HandleAsync(CreateStreet("A", "Uno"), CreateStreet("B", "Dos"), CreateStreet("C", "Tres"))
      .ConfigureAwait(false);

    Assert.That(_repository.RequestedSettlements, Is.EqualTo(["Uno", "Dos", "Tres"]));
  }

  [Test]
  [Category("FR-014")]
  public async Task CreatesOnceWhatTheRequestRepeatsAsync()
  {
    var result = await HandleAsync(
        CreateStreet("Roble", "Nueva"), CreateStreet("ROBLE", "nueva"), CreateStreet("Pino", "NUEVA"))
      .ConfigureAwait(false);

    var added = _repository.Added!;
    Assert.Multiple(() =>
    {
      Assert.That(result, Is.EqualTo(new CreateAddressResult(InMemoryAddressRepository.NewAddressId, true)));
      Assert.That(added.StreetA, Is.SameAs(added.Street));
      Assert.That(added.StreetB, Is.Not.SameAs(added.Street));
      Assert.That(added.StreetB!.Settlement, Is.SameAs(added.Street.Settlement));
    });
  }

  [Test]
  [Category("FR-014")]
  public async Task OnlyTheSettlementOfTheMainStreetGetsTheZipCodeAsync()
  {
    await HandleAsync(CreateStreet("Roble", "Nueva"), CreateStreet("Pino", "Otra")).ConfigureAwait(false);

    Assert.That(_repository.Added!.Street.Settlement.ZipCode, Is.EqualTo(ZipCode));
    Assert.That(_repository.Added.StreetA!.Settlement.ZipCode, Is.Null);
  }

  [Test]
  [Category("FR-017")]
  public async Task DoesNotLookForAnIdenticalAddressOnANewStreetAsync()
  {
    await HandleAsync(CreateStreet("Roble", ExistingSettlement)).ConfigureAwait(false);

    Assert.That(_repository.SimilarSearches, Is.Zero);
    Assert.That(_repository.Added, Is.Not.Null);
  }

  [Test]
  [Category("FR-017")]
  public async Task ReturnsTheIdenticalAddressWithoutSavingAsync()
  {
    _repository.Addresses.Add(CreateStoredAddress(6, "4b"));
    _repository.Addresses.Add(CreateStoredAddress(7, "4B "));

    var result = await HandleAsync(CreateStreet(ExistingStreet, ExistingSettlement), internalNumber: "4B")
      .ConfigureAwait(false);

    Assert.That(result, Is.EqualTo(new CreateAddressResult(7, false)));
    Assert.That(_repository.Added, Is.Null);
  }

  private async Task<CreateAddressResult> HandleAsync(
    AddressStreetDTO street, AddressStreetDTO? streetA = null, AddressStreetDTO? streetB = null,
    string? internalNumber = null)
  {
    var address = new CreateAddressDTO
    {
      ZipCode = ZipCode,
      InternalNumber = internalNumber,
      Street = street,
      StreetA = streetA,
      StreetB = streetB
    };
    return await new CreateAddressCommandHandler(_repository)
      .HandleAsync(new CreateAddressCommand(address), CancellationToken.None)
      .ConfigureAwait(false);
  }

  private static Address CreateStoredAddress(long id, string internalNumber) =>
    new() { Id = id, StreetId = ExistingStreetId, ZipCode = ZipCode, InternalNumber = internalNumber };

  private static AddressStreetDTO CreateStreet(string name, string settlementName) =>
    new() { Name = name, SettlementName = settlementName, SettlementTypeId = 1, LocalityId = LocalityId };
}
