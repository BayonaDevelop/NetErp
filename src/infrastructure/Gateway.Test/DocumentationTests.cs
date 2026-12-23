using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Gateway.Test;

[TestFixture]
public sealed class DocumentationTests : GatewayTestBase
{
  [TestCase("/swagger")]
  [TestCase("/swagger/index.html")]
  [TestCase("/scalar")]
  [TestCase("/scalar/")]
  public async Task PublishesSwaggerUiAndScalarAsync(string path)
  {
    using var client = Factory.CreateClient();

    using var response = await client.GetAsync(path, CancellationToken.None).ConfigureAwait(false);

    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("text/html"));
  }

  [Test]
  public void ListsTheDocumentOfEachApi()
  {
    var documents = Factory.Services.GetRequiredService<IConfiguration>()
      .GetSection("ApiDocuments")
      .GetChildren()
      .Select(document => $"{document["Name"]}|{document["Title"]}|{document["Url"]}");

    Assert.That(documents, Is.EqualTo(
    [
      "addresses-v1|Addresses v1|/openapi/addresses/v1.json",
      "identity-v1|Identity v1|/openapi/identity/v1.json"
    ]));
  }
}
