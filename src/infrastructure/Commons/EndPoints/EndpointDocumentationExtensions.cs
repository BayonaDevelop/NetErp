using System.Text.Json;
using System.Text.Json.Nodes;
using Commons.I18n;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace Commons.EndPoints;

public static class EndpointDocumentationExtensions
{
  private const string JsonContentType = "application/json";

  public static RouteHandlerBuilder WithPaginationDocumentation(this RouteHandlerBuilder builder) =>
    builder.AddOpenApiOperationTransformer((operation, context, _) =>
    {
      var localizer = context.ApplicationServices.GetRequiredService<ResxLocalizer>();
      operation.Parameters ??= [];
      operation.Parameters.Add(new OpenApiParameter
      {
        Name = PaginationDTO.HeaderName,
        In = ParameterLocation.Header,
        Description = localizer[CommonMessages.PaginationRequestDescription],
        Content = CreateContent(
          new Dictionary<string, IOpenApiSchema>
          {
            ["page"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Minimum = "1", Default = 1 },
            ["page_size"] = new OpenApiSchema
            {
              Type = JsonSchemaType.Integer,
              Minimum = "1",
              Maximum = PaginationValidator.MaximumPageSize.ToString(),
              Default = 10
            }
          },
          new PaginationDTO())
      });

      var response = (OpenApiResponse)operation.Responses!["200"];
      response.Headers = new Dictionary<string, IOpenApiHeader>
      {
        [PaginationDTO.HeaderName] = new OpenApiHeader
        {
          Required = true,
          Description = localizer[CommonMessages.PaginationResponseDescription],
          Content = CreateContent(
            new[] { "page", "page_size", "total_count", "total_pages" }.ToDictionary(
              name => name, IOpenApiSchema (_) => new OpenApiSchema { Type = JsonSchemaType.Integer }),
            new PaginationDTO().WithTotal(57))
        }
      };
      return Task.CompletedTask;
    });

  public static RouteHandlerBuilder WithRequiredIdentifier(
    this RouteHandlerBuilder builder, string name, string format, int example) =>
    builder.AddOpenApiOperationTransformer((operation, _, _) =>
    {
      var parameter = (OpenApiParameter)operation.Parameters!
        .Single(item => string.Compare(item.Name, name, StringComparison.Ordinal) == 0);
      parameter.Required = true;
      parameter.Schema = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = format };
      parameter.Example = example;
      return Task.CompletedTask;
    });

  public static RouteHandlerBuilder WithResponseExample(
    this RouteHandlerBuilder builder, int statusCode, object example) =>
    builder.AddOpenApiOperationTransformer((operation, context, _) =>
    {
      SetExample(operation.Responses![statusCode.ToString()].Content!, example, context);
      return Task.CompletedTask;
    });

  public static RouteHandlerBuilder WithRequestExample(this RouteHandlerBuilder builder, object example) =>
    builder.AddOpenApiOperationTransformer((operation, context, _) =>
    {
      SetExample(operation.RequestBody!.Content!, example, context);
      return Task.CompletedTask;
    });

  private static void SetExample(
    IDictionary<string, IOpenApiMediaType> content, object example, OpenApiOperationTransformerContext context)
  {
    var options = context.ApplicationServices
      .GetRequiredService<IOptions<JsonOptions>>()
      .Value.SerializerOptions;
    ((OpenApiMediaType)content[JsonContentType]).Example = JsonSerializer.SerializeToNode(example, options);
  }

  private static Dictionary<string, IOpenApiMediaType> CreateContent(
    IDictionary<string, IOpenApiSchema> properties, PaginationDTO example) =>
    new()
    {
      [JsonContentType] = new OpenApiMediaType
      {
        Schema = new OpenApiSchema { Type = JsonSchemaType.Object, Properties = properties },
        Example = JsonNode.Parse(JsonSerializer.Serialize(example))
      }
    };
}
