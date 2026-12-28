using System.Text.Json;
using System.Text.Json.Serialization;
using Commons.AppServices;
using Commons.EndPoints;
using Commons.ExceptionHandlers;
using Commons.Observability;
using Company.Application.Contracts;
using Company.Application.Resources;
using Company.Application.Saga;
using Company.Infrastructure.Persistence;
using Company.Infrastructure.Saga;
using Saga.AppServices;

const string SpecName = "Company";
var userValidationTimeToLive = TimeSpan.FromSeconds(30);

var builder = WebApplication.CreateBuilder(args);

builder.AddObservability("company-api");
builder.Services.ConfigureHttpJsonOptions(options =>
{
  options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
  options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});
builder.Services
  .AddExceptionHandling()
  .RegistrationOfI18n(CompanyMessages.Resources)
  .RegistrationOfOpenApi(SpecName)
  .RegistrationOfApplicationServices(typeof(CompanyMessages).Assembly)
  .RegistrationOfMessageHandlers(typeof(CompanyMessages).Assembly)
  .RegistrationOfInfrastructureServices<CompanyDbContext>(
    builder.Configuration, typeof(CompanyDbContext).Assembly, SpecName)
  .RegistrationOfHealthChecks<CompanyDbContext>()
  .AddCompanyRegistration()
  .RegistrationOfOrchestratorMessaging<CompanyDbContext>(builder.Configuration, SpecName, messaging => messaging
    .Handles<UserValidated>()
    .Handles<AddressRegistered>()
    .Handles<UserRegistered>()
    .Handles<UserReleased>()
    .Handles<AddressReleased>()
    .Sends<ValidateUser>(userValidationTimeToLive)
    .SendsThroughOutbox<RegisterAddress>()
    .SendsThroughOutbox<RegisterUser>()
    .SendsThroughOutbox<ReleaseUser>()
    .SendsThroughOutbox<ReleaseAddress>())
  .RegistrationOfSaga<CompanyRegistrationSaga, CompanyRegistrationStore>();

var app = builder.Build();

// El idioma se establece antes del manejo de errores para que sus mensajes salgan traducidos.
app.UseRequestLocalization();
app.UseExceptionHandler();
app.MapOpenApi();
app.MapHealthEndpoint(SpecName);
app.MapEndpoints(SpecName, typeof(Program).Assembly);

await app.RunAsync().ConfigureAwait(false);
