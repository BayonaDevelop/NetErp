using Commons.Messaging;
using Commons.Messaging.Contracts;
using Company.Infrastructure.Persistence;

namespace Company.Test.Integration;

/// <summary>
/// Entrega los mensajes solo después de confirmar la transacción, como el outbox real.
/// </summary>
internal sealed class FakeMessageOutbox(CompanyDbContext context, FakeBus bus) : IMessageOutbox
{
  private readonly List<ISagaMessage> _pending = [];

  public async Task EnqueueAsync(ISagaMessage message, CancellationToken cancellationToken)
  {
    bus.EnsureCanSend(message);
    _pending.Add(message);
    await Task.CompletedTask.ConfigureAwait(false);
  }

  public async Task CommitAsync(CancellationToken cancellationToken)
  {
    await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    await context.Database.CurrentTransaction!.CommitAsync(cancellationToken).ConfigureAwait(false);
    ISagaMessage[] messages = [.. _pending];
    _pending.Clear();
    foreach (var message in messages)
    {
      await bus.DeliverAsync(message, cancellationToken).ConfigureAwait(false);
    }
  }
}
