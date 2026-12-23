using System.Text.Json;

namespace Identity.Test.Integration;

/// <summary>
/// Compara el documento generado con specs/002-identity/contracts/identity-api.openapi.yaml.
/// </summary>
[TestFixture]
[Category("FR-021")]
public sealed class OpenApiContractTests
{
  private const string BasePath = "/api/v1/identity";
  private const string PaginationHeader = "X-Pagination";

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
  [Category("FR-001")]
  public void ContainsTheSevenOperationsAndHealth()
  {
    var operations =
      from path in _document.GetProperty("paths").EnumerateObject()
      from method in path.Value.EnumerateObject()
      select $"{method.Name} {path.Name}";

    Assert.That(operations, Is.EquivalentTo(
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
    var operation = ReadOperation(method, path);

    Assert.Multiple(() =>
    {
      Assert.That(operation.GetProperty("operationId").GetString(), Is.EqualTo(operationId));
      Assert.That(operation.GetProperty("summary").GetString(), Is.Not.Empty.And.Not.EqualTo($"{operationId}Summary"));
      Assert.That(
        operation.GetProperty("description").GetString(), Is.Not.Empty.And.Not.EqualTo($"{operationId}Description"));
      Assert.That(
        operation.GetProperty("responses").EnumerateObject().Select(response => response.Name),
        Is.EquivalentTo(statuses.Split(' ')));
      Assert.That(ReadParameters(operation).Select(ReadName), Does.Contain("Accept-Language"));
      Assert.That(operation.TryGetProperty("security", out _), Is.EqualTo(requiresToken));
    });
  }

  [TestCase("post", "/users", "201", true)]
  [TestCase("post", "/login", "200", true)]
  [TestCase("post", "/refresh-token", "200", true)]
  [TestCase("get", "/users", "200", false)]
  [TestCase("get", "/users/{id}", "200", false)]
  [TestCase("get", "/roles", "200", false)]
  [TestCase("get", "/health", "200", false)]
  [TestCase("get", "/health", "503", false)]
  public void OperationIncludesExamples(string method, string path, string status, bool hasBody)
  {
    var operation = ReadOperation(method, path);

    Assert.That(HasExample(operation.GetProperty("responses").GetProperty(status)), Is.True, "respuesta");
    Assert.That(operation.TryGetProperty("requestBody", out var body), Is.EqualTo(hasBody));
    Assert.That(!hasBody || HasExample(body), Is.True, "petición");
  }

  [Test]
  public void DeclaresTheBearerScheme()
  {
    var scheme = _document.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");

    Assert.That(scheme.GetProperty("type").GetString(), Is.EqualTo("http"));
    Assert.That(scheme.GetProperty("scheme").GetString(), Is.EqualTo("bearer"));
  }

  [Test]
  [Category("FR-016")]
  public void DocumentsThePaginationHeaderAsTextWithAJsonExample()
  {
    var header = ReadParameters(ReadOperation("get", "/users"))
      .Single(parameter => string.Compare(ReadName(parameter), PaginationHeader, StringComparison.Ordinal) == 0);

    Assert.Multiple(() =>
    {
      Assert.That(header.GetProperty("in").GetString(), Is.EqualTo("header"));
      Assert.That(header.GetProperty("schema").GetProperty("type").GetString(), Is.EqualTo("string"));
      Assert.That(header.TryGetProperty("content", out _), Is.False);
      Assert.That(header.GetProperty("example").GetString(), Is.EqualTo("""{"page":1,"page_size":10}"""));
    });
  }

  [Test]
  [Category("FR-020")]
  public void EveryPropertyNameIsInSnakeCase()
  {
    var names =
      from schema in _document.GetProperty("components").GetProperty("schemas").EnumerateObject()
      where schema.Value.TryGetProperty("properties", out _)
      from property in schema.Value.GetProperty("properties").EnumerateObject()
      select property.Name;

    Assert.That(names, Is.Not.Empty.And.All.Match("^[a-z]+(_[a-z]+)*$"));
  }

  private JsonElement ReadOperation(string method, string path) =>
    _document.GetProperty("paths").GetProperty($"{BasePath}{path}").GetProperty(method);

  private static IEnumerable<JsonElement> ReadParameters(JsonElement operation) =>
    operation.GetProperty("parameters").EnumerateArray();

  private static string ReadName(JsonElement parameter) => parameter.GetProperty("name").GetString()!;

  private static bool HasExample(JsonElement element) =>
    element.GetProperty("content").EnumerateObject().All(content => content.Value.TryGetProperty("example", out _));
}
