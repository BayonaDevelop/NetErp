using Commons.Messaging;
using Commons.Messaging.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Test.Integration;

public abstract class MessageTestBase : ApiTestBase
{
  protected const string AdministratorRole = "ADMIN";

  /// <summary>
  /// Entrega el mensaje como lo haría el bus y devuelve la respuesta que envió el servicio.
  /// </summary>
  protected async Task<TAnswer> HandleAsync<TMessage, TAnswer>(TMessage message)
    where TMessage : class, ISagaMessage where TAnswer : ISagaMessage =>
    await HandleAsync<TMessage, TAnswer>(Factory, message).ConfigureAwait(false);

  protected static async Task<TAnswer> HandleAsync<TMessage, TAnswer>(IdentityApiFactory factory, TMessage message)
    where TMessage : class, ISagaMessage where TAnswer : ISagaMessage
  {
    var previousAnswers = factory.Sender.Sent.Count;
    await factory.Services.GetRequiredService<MessageDispatcher>().DispatchAsync(message, CancellationToken.None)
      .ConfigureAwait(false);
    var answer = factory.Sender.Sent.Skip(previousAnswers).OfType<TAnswer>().Single();
    Assert.That(answer.SagaId, Is.EqualTo(message.SagaId));
    return answer;
  }

  protected static async Task<int> CountUsersAsync()
  {
    var context = SqlServerFixture.CreateContext();
    await using (context.ConfigureAwait(false))
    {
      return await context.Users.CountAsync(CancellationToken.None).ConfigureAwait(false);
    }
  }
}
