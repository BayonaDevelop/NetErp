using System.Text.Json.Nodes;
using Commons.I18n;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace Commons.AppServices;

public static class OpenApiServicesExtensions
{
  private const string ProblemContentType = "application/problem+json";

  private static readonly Dictionary<string, (string TitleKey, string? DetailKey)> Problems = new()
  {
    ["400"] = (CommonMessages.ValidationErrorTitle, CommonMessages.ValidationErrorDetail),
    ["401"] = (CommonMessages.UnauthorizedTitle, CommonMessages.UnauthorizedDetail),
    ["404"] = (CommonMessages.NotFoundTitle, null),
    ["429"] = (CommonMessages.TooManyRequestsTitle, CommonMessages.TooManyRequestsDetail),
    ["500"] = (CommonMessages.InconsistentDataTitle, CommonMessages.InconsistentDataDetail),
    ["503"] = (CommonMessages.ServiceUnavailableTitle, CommonMessages.ServiceUnavailableDetail)
  };

  public static IServiceCollection RegistrationOfOpenApi(this IServiceCollection services, string specName) =>
    services.AddOpenApi("v1", options =>
    {
      options.AddDocumentTransformer((document, _, _) =>
      {
        document.Info = new OpenApiInfo { Title = $"{specName} API", Version = "v1" };
        document.Servers = [new OpenApiServer { Url = "/" }];
        return Task.CompletedTask;
      });
      options.AddOperationTransformer((operation, context, _) =>
      {
        var localizer = context.ApplicationServices.GetRequiredService<ResxLocalizer>();
        Localize(operation, localizer);
        AddAcceptLanguage(operation, localizer);
        DescribeProblems(operation, localizer);
        return Task.CompletedTask;
      });
    });

  private static void Localize(OpenApiOperation operation, ResxLocalizer localizer)
  {
    operation.Summary = localizer[operation.Summary ?? string.Empty];
    operation.Description = localizer[operation.Description ?? string.Empty];
    foreach (var parameter in operation.Parameters ?? [])
    {
      parameter.Description = localizer[parameter.Description ?? string.Empty];
    }
  }

  private static void AddAcceptLanguage(OpenApiOperation operation, ResxLocalizer localizer)
  {
    operation.Parameters ??= [];
    operation.Parameters.Add(new OpenApiParameter
    {
      Name = "Accept-Language",
      In = ParameterLocation.Header,
      Description = localizer[CommonMessages.AcceptLanguageDescription],
      Schema = new OpenApiSchema
      {
        Type = JsonSchemaType.String,
        Enum = [.. MultiLanguageExtensions.SupportedLanguages.Select(language => JsonValue.Create(language)!)],
        Default = MultiLanguageExtensions.DefaultLanguage
      }
    });
  }

  private static void DescribeProblems(OpenApiOperation operation, ResxLocalizer localizer)
  {
    foreach (var (status, response) in operation.Responses ?? [])
    {
      if (!Problems.TryGetValue(status, out var problem)
        || response.Content is null
        || !response.Content.TryGetValue(ProblemContentType, out var content))
      {
        continue;
      }

      response.Description = localizer[problem.TitleKey];
      var example = new JsonObject
      {
        ["title"] = localizer[problem.TitleKey],
        ["status"] = int.Parse(status)
      };
      if (problem.DetailKey is not null)
      {
        example["detail"] = localizer[problem.DetailKey];
      }

      ((OpenApiMediaType)content).Example = example;
    }
  }
}
