using Microsoft.AspNetCore.OpenApi;

namespace Identity.Api.Authentication;

public static class BearerOpenApiExtensions
{
  public static IServiceCollection AddBearerSecurityScheme(this IServiceCollection services) =>
    services.Configure<OpenApiOptions>("v1", options =>
    {
      options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
      options.AddOperationTransformer<BearerSecuritySchemeTransformer>();
    });
}
