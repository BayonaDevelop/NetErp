using System.Net;

namespace Identity.Test.Integration;

[TestFixture]
[Category("HU1")]
[Category("FR-003")]
public sealed class CreateUserConcurrencyTests : ApiTestBase
{
  [Test]
  public async Task OnlyOneOfTwoSimultaneousSignUpsIsAcceptedAsync()
  {
    var responses = await Task.WhenAll(
        PostAsync("/users", TestData.NewUser(), CancellationToken.None),
        PostAsync("/users", TestData.NewUser(companyId: TestData.OtherCompanyId), CancellationToken.None))
      .ConfigureAwait(false);

    Assert.That(
      responses.Select(response => response.Status),
      Is.EquivalentTo([HttpStatusCode.Created, HttpStatusCode.BadRequest]));
    var rejected = responses.Single(response => response.Status == HttpStatusCode.BadRequest);
    Assert.That(rejected.ErrorKeys, Is.EqualTo(["email"]));
  }
}
