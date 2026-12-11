using System.Text.Json;

namespace Addresses.Test.Integration;

/// <summary>
/// Compara el documento generado con specs/001-addresses/contracts/addresses-api.openapi.yaml.
/// </summary>
[TestFixture]
public sealed class OpenApiContractTests
{
  private const string BasePath = "/api/v1/addresses";
  private const string PaginationHeader = "X-Pagination";

  private JsonElement _document;

  [OneTimeSetUp]
  public async Task LoadDocumentAsync()
  {
    using var factory = new AddressesApiFactory();
    using var client = factory.CreateClient();
    var json = await client.GetStringAsync("/openapi/v1.json", CancellationToken.None).ConfigureAwait(false);
    _document = JsonSerializer.Deserialize<JsonElement>(json);
  }

  [Test]
  public void DocumentContainsOnlyTheNineOperations()
  {
    var operations =
      from path in _document.GetProperty("paths").EnumerateObject()
      from method in path.Value.EnumerateObject()
      select $"{method.Name} {path.Name}";

    Assert.That(operations, Is.EquivalentTo(new[]
    {
      $"get {BasePath}/countries",
      $"get {BasePath}/states",
      $"get {BasePath}/municipalities",
      $"get {BasePath}/localities",
      $"get {BasePath}/settlement-types",
      $"get {BasePath}/settlements",
      $"get {BasePath}/streets",
      $"post {BasePath}",
      $"get {BasePath}/{{id}}"
    }));
  }

  [TestCase("get", "/countries", "GetCountries", "", "200 400 503", true)]
  [TestCase("get", "/states", "GetStates", "country_id", "200 400 503", true)]
  [TestCase("get", "/municipalities", "GetMunicipalities", "state_id", "200 400 503", true)]
  [TestCase("get", "/localities", "GetLocalities", "municipality_id", "200 400 503", true)]
  [TestCase("get", "/settlements", "GetSettlements", "locality_id", "200 400 503", true)]
  [TestCase("get", "/streets", "GetStreets", "settlement_id", "200 400 503", true)]
  [TestCase("get", "/settlement-types", "GetSettlementTypes", "", "200 503", false)]
  [TestCase("post", "", "CreateAddress", "", "200 201 400 503", false)]
  [TestCase("get", "/{id}", "GetAddressById", "id", "200 400 404 500 503", false)]
  public void OperationMatchesTheContract(
    string method, string path, string operationId, string requiredParameter, string statuses, bool isPaged)
  {
    var operation = _document.GetProperty("paths").GetProperty(BasePath + path).GetProperty(method);
    var parameters = operation.GetProperty("parameters").EnumerateArray().ToList();
    var responses = operation.GetProperty("responses");

    Assert.Multiple(() =>
    {
      Assert.That(operation.GetProperty("operationId").GetString(), Is.EqualTo(operationId));
      Assert.That(operation.GetProperty("summary").GetString(), Is.Not.Empty.And.Not.EqualTo($"{operationId}Summary"));
      Assert.That(
        operation.GetProperty("description").GetString(), Is.Not.Empty.And.Not.EqualTo($"{operationId}Description"));
      Assert.That(string.Join(' ', parameters.Where(IsRequired).Select(GetName)), Is.EqualTo(requiredParameter));
      Assert.That(parameters.Select(GetName), Does.Contain("Accept-Language"));
      Assert.That(parameters.Select(GetName).Contains(PaginationHeader), Is.EqualTo(isPaged));
      Assert.That(responses.GetProperty("200").TryGetProperty("headers", out _), Is.EqualTo(isPaged));
      Assert.That(
        responses.EnumerateObject().Select(response => response.Name), Is.EquivalentTo(statuses.Split(' ')));
      Assert.That(responses.EnumerateObject().All(response => HasExample(response.Value)), Is.True, "ejemplos");
    });
  }

  [Test]
  public void RequiredIdentifiersAreDocumentedAsIntegers()
  {
    var parameters =
      from path in _document.GetProperty("paths").EnumerateObject()
      from operation in path.Value.EnumerateObject()
      from parameter in operation.Value.GetProperty("parameters").EnumerateArray()
      where IsRequired(parameter)
      select parameter.GetProperty("schema").GetProperty("type").GetString();

    Assert.That(parameters, Has.Exactly(6).Items.And.All.EqualTo("integer"));
  }

  [Test]
  public void CreateAddressDocumentsItsBodyAndExample()
  {
    var body = _document.GetProperty("paths").GetProperty(BasePath).GetProperty("post").GetProperty("requestBody");

    var example = body.GetProperty("content").GetProperty("application/json").GetProperty("example");
    Assert.That(example.GetProperty("street").GetProperty("settlement_name").GetString(), Is.EqualTo("Americana"));
  }

  [Test]
  public void EveryPropertyNameIsInSnakeCase()
  {
    var names =
      from schema in _document.GetProperty("components").GetProperty("schemas").EnumerateObject()
      from property in schema.Value.GetProperty("properties").EnumerateObject()
      select property.Name;

    Assert.That(names, Is.All.Match("^[a-z]+(_[a-z]+)*$"));
  }

  private static string GetName(JsonElement parameter) => parameter.GetProperty("name").GetString()!;

  private static bool IsRequired(JsonElement parameter) =>
    parameter.TryGetProperty("required", out var required) && required.GetBoolean();

  private static bool HasExample(JsonElement response) =>
    response.GetProperty("content").EnumerateObject().All(content => content.Value.TryGetProperty("example", out _));
}
