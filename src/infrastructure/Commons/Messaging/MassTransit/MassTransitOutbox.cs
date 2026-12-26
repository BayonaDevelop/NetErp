using Commons.Messaging.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Commons.Messaging.MassTransit;

public sealed class MassTransitOutbox<TContext>(
  TContext dbContext, ISendEndpointProvider endpoints, MessagingSettings settings) : IMessageOutbox
  where TContext : DbContext
{
  public async Task EnqueueAsync(ISagaMessage message, CancellationToken cancellationToken)
  {
    var type = message.GetType();
    var endpoint = await endpoints
      .GetSendEndpoint(new Uri($"queue:{QueueNames.For(type, settings.QueuePrefix)}"))
      .ConfigureAwait(false);
    await endpoint.Send(message, type, cancellationToken).ConfigureAwait(false);
  }

  public async Task CommitAsync(CancellationToken cancellationToken)
  {
    await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    if (dbContext.Database.CurrentTransaction is { } transaction)
    {
      await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
  }
}
