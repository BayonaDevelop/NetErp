using System.Net;

namespace Addresses.Test.Integration;

[TestFixture]
[Category("HU8")]
[Category("FR-012")]
public sealed class CreateAddressLimitsTests : CreateAddressTestBase
{
  [Test]
  public async Task AcceptsValuesAtTheirMaximumLengthAsync()
  {
    var body = AddressBody(StreetBody(), new string('1', 15));
    body["internal_number"] = new string('2', 10);
    body["external_number"] = new string('3', 10);
    body["indications"] = new string('x', 5000);

    var response = await PostAsync(body, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created));
    var address = await LoadAddressAsync(response, CancellationToken.None).ConfigureAwait(false);
    Assert.That(address.Indications, Has.Length.EqualTo(5000));
  }
}
