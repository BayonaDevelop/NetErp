using System.Reflection;
using Commons.Messaging.Contracts;
using AddressesContracts = Addresses.Application.Contracts;
using CompanyContracts = Company.Application.Contracts;
using IdentityContracts = Identity.Application.Contracts;

namespace Company.Test.Unit;

/// <summary>
/// Los contratos de Company son copias de los de Addresses e Identity: si una cambia sin la otra, los servicios
/// dejan de entenderse.
/// </summary>
[TestFixture]
public sealed class ContractCopiesTests
{
  private static readonly Type[] Copies = ContractsBesides(typeof(CompanyContracts.RegisterAddress));

  private static readonly Type[] Originals =
  [
    .. ContractsBesides(typeof(AddressesContracts.RegisterAddress)),
    .. ContractsBesides(typeof(IdentityContracts.RegisterUser))
  ];

  [TestCaseSource(nameof(Copies))]
  public void TheCopyMatchesItsOriginal(Type copy)
  {
    var original = Originals.Single(type => string.Compare(type.Name, copy.Name, StringComparison.Ordinal) == 0);

    Assert.That(NameOf(copy), Is.EqualTo(NameOf(original)));
    Assert.That(Describe(copy), Is.EqualTo(Describe(original)));
  }

  [TestCaseSource(nameof(Copies))]
  [TestCaseSource(nameof(Originals))]
  public void EveryMessageHasAFixedName(Type contract) =>
    Assert.That(NameOf(contract) is not null, Is.EqualTo(contract.IsAssignableTo(typeof(ISagaMessage))));

  private static Type[] ContractsBesides(Type contract) =>
  [
    .. contract.Assembly.GetExportedTypes()
      .Where(type => string.Compare(type.Namespace, contract.Namespace, StringComparison.Ordinal) == 0)
  ];

  private static string? NameOf(Type contract) => contract.GetCustomAttribute<MessageNameAttribute>()?.Urn.ToString();

  private static string[] Describe(Type contract)
  {
    NullabilityInfoContext nullability = new();
    return
    [
      .. contract.GetProperties().Select(property =>
        $"{property.Name}: {Describe(property.PropertyType, contract.Namespace!)} {nullability.Create(property).ReadState}")
    ];
  }

  private static string Describe(Type type, string contractNamespace) =>
    type.ToString().Replace($"{contractNamespace}.", string.Empty, StringComparison.Ordinal);
}
