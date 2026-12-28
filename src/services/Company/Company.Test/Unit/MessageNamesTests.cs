using System.Collections;
using Company.Application.Contracts;
using MassTransit;

namespace Company.Test.Unit;

/// <summary>
/// MassTransit escribe en cada mensaje su nombre y los de sus interfaces. Son parte del contrato: no deben
/// cambiar aunque las clases cambien de espacio de nombres.
/// </summary>
[TestFixture]
public sealed class MessageNamesTests
{
  private const string SagaMessage = "urn:message:Commons.Messaging.Contracts:ISagaMessage";
  private const string LocalizedMessage = "urn:message:Commons.Messaging.Contracts:ILocalizedMessage";

  private static IEnumerable Requests()
  {
    yield return new TestCaseData(typeof(RegisterAddress), "urn:message:Addresses:RegisterAddress");
    yield return new TestCaseData(typeof(ReleaseAddress), "urn:message:Addresses:ReleaseAddress");
    yield return new TestCaseData(typeof(ValidateUser), "urn:message:Identity:ValidateUser");
    yield return new TestCaseData(typeof(RegisterUser), "urn:message:Identity:RegisterUser");
    yield return new TestCaseData(typeof(ReleaseUser), "urn:message:Identity:ReleaseUser");
  }

  private static IEnumerable Answers()
  {
    yield return new TestCaseData(typeof(AddressRegistered), "urn:message:Addresses:AddressRegistered");
    yield return new TestCaseData(typeof(AddressReleased), "urn:message:Addresses:AddressReleased");
    yield return new TestCaseData(typeof(UserValidated), "urn:message:Identity:UserValidated");
    yield return new TestCaseData(typeof(UserRegistered), "urn:message:Identity:UserRegistered");
    yield return new TestCaseData(typeof(UserReleased), "urn:message:Identity:UserReleased");
  }

  [TestCaseSource(nameof(Requests))]
  public void ARequestKeepsItsNames(Type message, string name) =>
    Assert.That(NamesOf(message), Is.EquivalentTo([name, LocalizedMessage, SagaMessage]));

  [TestCaseSource(nameof(Answers))]
  public void AnAnswerKeepsItsNames(Type message, string name) =>
    Assert.That(NamesOf(message), Is.EquivalentTo([name, SagaMessage]));

  private static string[] NamesOf(Type message) => MessageTypeCache.GetMessageTypeNames(message);
}
