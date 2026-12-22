using System.Net;

namespace Identity.Test.Integration;

[TestFixture]
public sealed class GetUserTests : ApiTestBase
{
  [Test]
  public async Task ReturnsOnlyIdEmailAndStatusAsync()
  {
    var token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);
    var otherId = await CreateUserAsync(CancellationToken.None, "luis@empresa.mx").ConfigureAwait(false);

    var response = await GetAsync($"/users/{otherId}", CancellationToken.None, token).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(
        response.Body.EnumerateObject().Select(property => property.Name),
        Is.EquivalentTo(["id", "email", "is_active"]));
      Assert.That(response.Body.GetProperty("id").GetGuid(), Is.EqualTo(otherId));
      Assert.That(response.Text("email"), Is.EqualTo("luis@empresa.mx"));
      Assert.That(response.Body.GetProperty("is_active").GetBoolean(), Is.True);
    });
  }

  [TestCase(null, "No encontrado")]
  [TestCase("en-US", "Not found")]
  public async Task UnknownUserIsNotFoundAsync(string? language, string title)
  {
    var token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await GetAsync("/users/0193f0a2-7c4e-7b1a-9d35-2f6e8a1c4b70", CancellationToken.None, token, language: language)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.NotFound));
    Assert.That(response.Title, Is.EqualTo(title));
  }

  [Test]
  public async Task InvalidIdIsAMalformedRequestAsync()
  {
    var token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await GetAsync("/users/abc", CancellationToken.None, token).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
  }

  [Test]
  public async Task WithoutTokenIsUnauthorizedAsync()
  {
    var id = await CreateUserAsync(CancellationToken.None).ConfigureAwait(false);

    var response = await GetAsync($"/users/{id}", CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
  }
}
