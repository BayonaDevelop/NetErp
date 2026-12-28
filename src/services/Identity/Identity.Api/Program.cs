using System.Text.Json;
using System.Text.Json.Serialization;
using Commons.AppServices;
using Commons.EndPoints;
using Commons.ExceptionHandlers;
using Commons.Observability;
using Identity.Api.Authentication;
using Identity.Api.Security;
using Identity.Application.Contracts;
using Identity.Application.Resources;
using Identity.Application.Security;
using Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.HttpOverrides;
using Saga.AppServices;

const string SpecName = "Identity";

var builder = WebApplication.CreateBuilder(args);

builder.AddObservability("identity-api");

builder.Services.ConfigureHttpJsonOptions(options =>
{
  options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
  options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
  options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
  options.ForwardLimit = 1;
  options.KnownIPNetworks.Clear();
  options.KnownProxies.Clear();
});

builder.Services
  .AddSingleton(TimeProvider.System)
  .AddHttpContextAccessor()
  .AddScoped<IClientAddressAccessor, ClientAddressAccessor>()
  .AddTokenSettings(builder.Configuration)
  .AddExceptionHandling()
  .RegistrationOfI18n(IdentityMessages.Resources)
  .RegistrationOfOpenApi(SpecName)
  .RegistrationOfApplicationServices(typeof(IdentityMessages).Assembly)
  .RegistrationOfMessageHandlers(typeof(IdentityMessages).Assembly)
  .RegistrationOfInfrastructureServices<IdentityDbContext>(
    builder.Configuration, typeof(IdentityDbContext).Assembly, SpecName)
  .RegistrationOfHealthChecks<IdentityDbContext>()
  .RegistrationOfMessaging<IdentityDbContext>(builder.Configuration, messaging => messaging
    .Handles<ValidateUser>()
    .Handles<RegisterUser>()
    .Handles<ReleaseUser>()
    .Sends<UserValidated>()
    .Sends<UserRegistered>()
    .Sends<UserReleased>())
  .AddBearerSecurityScheme()
  .AddJwtAuthentication();

var app = builder.Build();

app.UseForwardedHeaders();
app.UseRequestLocalization();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapOpenApi();
app.MapHealthEndpoint(SpecName);
app.MapEndpoints(SpecName, typeof(Program).Assembly);

await app.RunAsync().ConfigureAwait(false);
