using System.Net;

namespace Identity.Test.Integration;

[TestFixture]
[Category("HU6")]
[Category("FR-017")]
public sealed class GetUserTests : ApiTestBase
{
  private string _token = null!;

  [SetUp]
  public async Task LogInAsync() =>
    _token = await CreateUserAndLoginAsync(CancellationToken.None).ConfigureAwait(false);

  [TestCase(true)]
  [TestCase(false)]
  [Category("CA11")]
  public async Task ReturnsOnlyTheIdentifierTheEmailAndTheStatusAsync(bool isActive)
  {
    var id = await CreateUserAsync(CancellationToken.None, TestData.OtherEmail).ConfigureAwait(false);
    if (!isActive)
    {
      await TestData.DeactivateAsync(TestData.OtherEmail, CancellationToken.None).ConfigureAwait(false);
    }

    var response = await GetAsync($"/users/{id}", CancellationToken.None, _token).ConfigureAwait(false);

    Assert.Multiple(() =>
    {
      Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(
        response.Body.EnumerateObject().Select(property => property.Name),
        Is.EquivalentTo(["id", "email", "is_active"]));
      Assert.That(response.Body.GetProperty("id").GetGuid(), Is.EqualTo(id));
      Assert.That(response.Text("email"), Is.EqualTo(TestData.OtherEmail));
      Assert.That(response.Body.GetProperty("is_active").GetBoolean(), Is.EqualTo(isActive));
    });
  }

  [Test]
  public async Task AnUnknownUserIsNotFoundAsync()
  {
    var response = await GetAsync($"/users/{Guid.CreateVersion7()}", CancellationToken.None, _token)
      .ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.NotFound));
  }

  [TestCase("abc")]
  [TestCase("7")]
  public async Task AnIdentifierThatIsNotAUuidIsAMalformedRequestAsync(string id)
  {
    var response = await GetAsync($"/users/{id}", CancellationToken.None, _token).ConfigureAwait(false);

    Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    Assert.That(response.Title, Is.EqualTo("Petición mal formada"));
  }
}
