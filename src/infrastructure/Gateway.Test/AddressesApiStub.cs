using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Gateway.Test;

/// <summary>
/// Servicio que responde con los datos de la petición recibida, para comprobar qué reenvía el Gateway.
/// </summary>
internal sealed class AddressesApiStub : IAsyncDisposable
{
  public const string PaginationResponse = """{"page":2,"page_size":5,"total_count":57,"total_pages":12}""";

  private readonly WebApplication _app;

  private AddressesApiStub(WebApplication app)
  {
    _app = app;
  }

  public string Address => _app.Urls.Single();

  public static async Task<AddressesApiStub> StartAsync(CancellationToken cancellationToken)
  {
    var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
    builder.WebHost.UseKestrelCore().UseUrls("http://127.0.0.1:0");
    var app = builder.Build();
    app.Run(async context => await EchoAsync(context, context.RequestAborted).ConfigureAwait(false));
    await app.StartAsync(cancellationToken).ConfigureAwait(false);
    return new AddressesApiStub(app);
  }

  public async ValueTask DisposeAsync()
  {
    await _app.DisposeAsync().ConfigureAwait(false);
  }

  private static async Task EchoAsync(HttpContext context, CancellationToken cancellationToken)
  {
    var request = context.Request;
    using var reader = new StreamReader(request.Body);
    var body = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
    context.Response.StatusCode = HttpMethods.IsPost(request.Method)
      ? StatusCodes.Status201Created
      : StatusCodes.Status200OK;
    context.Response.Headers["X-Pagination"] = PaginationResponse;
    context.Response.Headers.Location = "/api/v1/addresses/7";
    await context.Response.WriteAsJsonAsync(
      new ReceivedRequest(
        request.Method,
        $"{request.Path}{request.QueryString}",
        request.Headers.AcceptLanguage.ToString(),
        request.Headers["X-Pagination"].ToString(),
        body,
        request.Headers.Authorization.ToString(),
        request.Headers["X-Forwarded-For"].ToString()),
      cancellationToken).ConfigureAwait(false);
  }
}
