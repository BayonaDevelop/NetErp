using Commons.Messaging.Contracts;
using Microsoft.EntityFrameworkCore;
using Wolverine.EntityFrameworkCore;

namespace Commons.Messaging.Wolverine;

public sealed class WolverineOutbox<TContext>(IDbContextOutbox<TContext> outbox) : IMessageOutbox
  where TContext : DbContext
{
  public async Task EnqueueAsync(ISagaMessage message, CancellationToken cancellationToken) =>
    await outbox.SendAsync(message).ConfigureAwait(false);

  public async Task CommitAsync(CancellationToken cancellationToken) =>
    await outbox.SaveChangesAndFlushMessagesAsync(cancellationToken).ConfigureAwait(false);
}
