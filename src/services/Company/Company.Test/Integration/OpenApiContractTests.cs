using System.Text.Json;

namespace Company.Test.Integration;

/// <summary>
/// Compara el documento generado con specs/003-company/contracts/company-api.openapi.yaml.
/// </summary>
[TestFixture]
[Category("FR-016")]
public sealed class OpenApiContractTests
{
  private const string BasePath = "/api/v1/company";

  private JsonElement _document;

  [OneTimeSetUp]
  public async Task LoadDocumentAsync()
  {
    using var factory = new CompanyApiFactory();
    using var client = factory.CreateClient();
    var json = await client.GetStringAsync("/openapi/v1.json", CancellationToken.None).ConfigureAwait(false);
    _document = JsonSerializer.Deserialize<JsonElement>(json);
  }

  [Test]
  [Category("SC-008")]
  public void ContainsOnlyTheRegistrationAndHealth()
  {
    var operations =
      from path in _document.GetProperty("paths").EnumerateObject()
      from method in path.Value.EnumerateObject()
      select $"{method.Name} {path.Name}";

    Assert.That(operations, Is.EquivalentTo([$"post {BasePath}", $"get {BasePath}/health"]));
  }

  [TestCase("post", "", "RegisterCompany", "201 400 500 503", "201", true)]
  [TestCase("get", "/health", "GetHealth", "200 503", "200 503", false)]
  public void OperationMatchesTheContract(
    string method, string path, string operationId, string statuses, string statusesWithExample, bool hasBody)
  {
    var operation = _document.GetProperty("paths").GetProperty($"{BasePath}{path}").GetProperty(method);
    var responses = operation.GetProperty("responses");
    var parameters = operation.GetProperty("parameters").EnumerateArray();

    Assert.Multiple(() =>
    {
      Assert.That(operation.GetProperty("operationId").GetString(), Is.EqualTo(operationId));
      Assert.That(operation.GetProperty("summary").GetString(), Is.Not.Empty.And.Not.EqualTo($"{operationId}Summary"));
      Assert.That(
        operation.GetProperty("description").GetString(), Is.Not.Empty.And.Not.EqualTo($"{operationId}Description"));
      Assert.That(
        responses.EnumerateObject().Select(response => response.Name), Is.EquivalentTo(statuses.Split(' ')));
      Assert.That(
        statusesWithExample.Split(' ').All(status => HasExample(responses.GetProperty(status))), Is.True, "respuestas");
      Assert.That(operation.TryGetProperty("requestBody", out var body), Is.EqualTo(hasBody));
      Assert.That(!hasBody || HasExample(body), Is.True, "petición");
      Assert.That(
        parameters.Select(parameter => parameter.GetProperty("name").GetString()), Is.EqualTo(["Accept-Language"]));
      Assert.That(operation.TryGetProperty("security", out _), Is.False);
    });
  }

  [TestCase("RegisterCompanyDTO", "rfc curp legal_name commercial_name tax_regime address user")]
  [TestCase("CompanyAddressDTO", "zip_code internal_number external_number indications street street_a street_b")]
  [TestCase("CompanyAddressStreetDTO", "name settlement_name settlement_type_id locality_id")]
  [TestCase("CompanyUserDTO", "email password")]
  [TestCase("CompanyRegisteredDTO", "id address_id user_id")]
  public void SchemaHasThePropertiesOfTheContract(string schema, string properties)
  {
    var actual = _document.GetProperty("components").GetProperty("schemas").GetProperty(schema)
      .GetProperty("properties").EnumerateObject()
      .Select(property => property.Name);

    Assert.That(actual, Is.EquivalentTo(properties.Split(' ')));
  }

  private static bool HasExample(JsonElement element) =>
    element.GetProperty("content").EnumerateObject().All(content => content.Value.TryGetProperty("example", out _));
}
