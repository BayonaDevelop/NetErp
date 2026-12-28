using System.Text.Json;
using System.Text.Json.Serialization;
using Addresses.Application.Contracts;
using Addresses.Application.Resources;
using Addresses.Infrastructure.Persistence;
using Commons.AppServices;
using Commons.EndPoints;
using Commons.ExceptionHandlers;
using Commons.Observability;
using Saga.AppServices;

const string SpecName = "Addresses";

var builder = WebApplication.CreateBuilder(args);

builder.AddObservability("addresses-api");
builder.Services.ConfigureHttpJsonOptions(options =>
{
  options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
  options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});
builder.Services
  .AddExceptionHandling()
  .RegistrationOfI18n(AddressesMessages.Resources)
  .RegistrationOfOpenApi(SpecName)
  .RegistrationOfApplicationServices(typeof(AddressesMessages).Assembly)
  .RegistrationOfMessageHandlers(typeof(AddressesMessages).Assembly)
  .RegistrationOfInfrastructureServices<AddressesDbContext>(
    builder.Configuration, typeof(AddressesDbContext).Assembly, SpecName)
  .RegistrationOfHealthChecks<AddressesDbContext>()
  .RegistrationOfMessaging<AddressesDbContext>(builder.Configuration, messaging => messaging
    .Handles<RegisterAddress>()
    .Handles<ReleaseAddress>()
    .Sends<AddressRegistered>()
    .Sends<AddressReleased>());

var app = builder.Build();

// El idioma se establece antes del manejo de errores para que sus mensajes salgan traducidos.
app.UseRequestLocalization();
app.UseExceptionHandler();
app.MapOpenApi();
app.MapHealthEndpoint(SpecName);
app.MapEndpoints(SpecName, typeof(Program).Assembly);

await app.RunAsync().ConfigureAwait(false);
