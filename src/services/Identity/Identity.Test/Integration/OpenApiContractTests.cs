using System.Text.Json;
using System.Text.RegularExpressions;

namespace Identity.Test.Integration;

/// <summary>
/// Compara el documento generado con specs/002-identity/contracts/identity-api.openapi.yaml.
/// </summary>
[TestFixture]
public sealed partial class OpenApiContractTests
{
  private const string BasePath = "/api/v1/identity";

  private JsonElement _document;

  [OneTimeSetUp]
  public async Task LoadDocumentAsync()
  {
    using var factory = new IdentityApiFactory();
    using var client = factory.CreateClient();
    var json = await client.GetStringAsync("/openapi/v1.json", CancellationToken.None).ConfigureAwait(false);
    _document = JsonSerializer.Deserialize<JsonElement>(json);
  }

  [Test]
  public void DocumentContainsTheSevenOperationsAndHealth()
  {
    Assert.That(Operations().Select(operation => operation.Key), Is.EquivalentTo(
    [
      $"post {BasePath}/users",
      $"post {BasePath}/login",
      $"post {BasePath}/refresh-token",
      $"post {BasePath}/logout",
      $"get {BasePath}/users",
      $"get {BasePath}/users/{{id}}",
      $"get {BasePath}/roles",
      $"get {BasePath}/health"
    ]));
  }

  [TestCase("post", "/users", "CreateUser", "201 400 503", false)]
  [TestCase("post", "/login", "Login", "200 400 401 429 503", false)]
  [TestCase("post", "/refresh-token", "RefreshToken", "200 400 401 503", false)]
  [TestCase("post", "/logout", "Logout", "204 401 503", true)]
  [TestCase("get", "/users", "GetCompanyUsers", "200 400 401 503", true)]
  [TestCase("get", "/users/{id}", "GetUser", "200 400 401 404 503", true)]
  [TestCase("get", "/roles", "GetRoles", "200 401 503", true)]
  [TestCase("get", "/health", "GetHealth", "200 503", false)]
  public void OperationMatchesTheContract(
    string method, string path, string operationId, string statuses, bool requiresToken)
  {
    var operation = _document.GetProperty("paths").GetProperty($"{BasePath}{path}").GetProperty(method);
    var parameters = operation.GetProperty("parameters").EnumerateArray()
      .Select(parameter => parameter.GetProperty("name").GetString());

    Assert.Multiple(() =>
    {
      Assert.That(operation.GetProperty("operationId").GetString(), Is.EqualTo(operationId));
      Assert.That(
        operation.GetProperty("responses").EnumerateObject().Select(response => response.Name),
        Is.EquivalentTo(statuses.Split(' ')));
      Assert.That(parameters, Does.Contain("Accept-Language"));
      Assert.That(operation.TryGetProperty("security", out _), Is.EqualTo(requiresToken));
    });
  }

  [Test]
  public void BearerSchemeIsDeclared()
  {
    var scheme = _document.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");

    Assert.That(scheme.GetProperty("type").GetString(), Is.EqualTo("http"));
    Assert.That(scheme.GetProperty("scheme").GetString(), Is.EqualTo("bearer"));
  }

  [Test]
  public void PaginationHeaderIsTextWithAJsonExample()
  {
    var header = _document.GetProperty("paths").GetProperty($"{BasePath}/users").GetProperty("get")
      .GetProperty("parameters").EnumerateArray()
      .Single(parameter => parameter.GetProperty("name").GetString() == "X-Pagination");

    Assert.Multiple(() =>
    {
      Assert.That(header.GetProperty("in").GetString(), Is.EqualTo("header"));
      Assert.That(header.GetProperty("schema").GetProperty("type").GetString(), Is.EqualTo("string"));
      Assert.That(header.TryGetProperty("content", out _), Is.False);
      Assert.That(header.GetProperty("example").GetString(), Is.EqualTo("""{"page":1,"page_size":10}"""));
    });
  }

  [Test]
  public void PropertiesAreInSnakeCase()
  {
    var names =
      from schema in _document.GetProperty("components").GetProperty("schemas").EnumerateObject()
      where schema.Value.TryGetProperty("properties", out _)
      from property in schema.Value.GetProperty("properties").EnumerateObject()
      select property.Name;

    Assert.That(names, Is.Not.Empty.And.All.Matches(SnakeCase()));
  }

  private IEnumerable<KeyValuePair<string, JsonElement>> Operations() =>
    from path in _document.GetProperty("paths").EnumerateObject()
    from method in path.Value.EnumerateObject()
    select new KeyValuePair<string, JsonElement>($"{method.Name} {path.Name}", method.Value);

  [GeneratedRegex("^[a-z]+(_[a-z]+)*$")]
  private static partial Regex SnakeCase();
}
