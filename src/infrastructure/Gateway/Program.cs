using Commons.Observability;
using Gateway;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddObservability("gateway");
builder.Services
  .AddReverseProxy()
  .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
  .WithOrigins(AllowedOrigins.Read(builder.Configuration))
  .AllowAnyMethod()
  .WithHeaders("Authorization", "Content-Type", "Accept-Language", "X-Pagination")
  .WithExposedHeaders("X-Pagination")));
var documents = builder.Configuration.GetSection(ApiDocument.SectionName).Get<ApiDocument[]>() ?? [];

var app = builder.Build();

app.UseCors();
app.UseSwaggerUI(options =>
{
  foreach (var document in documents)
  {
    options.SwaggerEndpoint(document.Url, document.Title);
  }
});
app.MapScalarApiReference("/scalar", options =>
{
  foreach (var document in documents)
  {
    options.AddDocument(document.Name, document.Title, document.Url);
  }
});
app.MapReverseProxy();

await app.RunAsync().ConfigureAwait(false);
