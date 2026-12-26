using Commons.Messaging.Contracts;
using Company.Application.Contracts;
using Company.Application.Registration.Saga;
using Microsoft.Extensions.DependencyInjection;

namespace Company.Test.Integration;

/// <summary>
/// Deja una saga guardada, con el usuario validado y la dirección pedida, sin pasar por el endpoint.
/// </summary>
internal static class SagaStarter
{
  public static async Task<Guid> StartAsync(
    IServiceProvider services, DateTime now, CancellationToken cancellationToken)
  {
    var scope = services.CreateAsyncScope();
    await using (scope.ConfigureAwait(false))
    {
      var store = scope.ServiceProvider.GetRequiredService<ISagaStore>();
      var saga = CompanyRegistrationSaga.Begin("es-MX", TestData.Email, now);
      saga.UserValidated(
        new UserValidated(saga.Id, MessageOutcome.Succeeded, [], FakeBus.PasswordHash, FakeBus.AdministratorRoleId),
        now);
      await store.CreateAsync(saga, cancellationToken).ConfigureAwait(false);
      saga.Start(
        new CompanyData(TestData.LegalEntityRfc, null, TestData.LegalName, null, "601"),
        new AddressDataDTO(null, null, null, null, null, null, null), now);
      var result = await store.SaveAsync(saga, cancellationToken).ConfigureAwait(false);
      Assert.That(result, Is.EqualTo(SagaSaveResult.Saved));
      return saga.Id;
    }
  }
}
