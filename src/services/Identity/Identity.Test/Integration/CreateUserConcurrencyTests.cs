using System.Net;

namespace Identity.Test.Integration;

[TestFixture]
public sealed class CreateUserConcurrencyTests : ApiTestBase
{
  [Test]
  public async Task OnlyOneOfTwoSimultaneousSignUpsIsAcceptedAsync()
  {
    var first = PostAsync("/users", TestData.NewUser(), CancellationToken.None);
    var second = PostAsync("/users", TestData.NewUser(), CancellationToken.None);

    var responses = await Task.WhenAll(first, second).ConfigureAwait(false);

    Assert.That(
      responses.Select(response => response.Status),
      Is.EquivalentTo([HttpStatusCode.Created, HttpStatusCode.BadRequest]));
    Assert.That(responses.Single(response => response.Status == HttpStatusCode.BadRequest).ErrorKeys, Is.EqualTo(["email"]));
  }
}
