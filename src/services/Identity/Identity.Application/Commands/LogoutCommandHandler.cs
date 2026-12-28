using Commons.Mediator;
using Identity.Domain.Repositories;

namespace Identity.Application.Commands;

public sealed class LogoutCommandHandler(IUserRepository repository, TimeProvider clock)
  : ICommandHandler<LogoutCommand, bool>
{
  public async Task<bool> HandleAsync(LogoutCommand command, CancellationToken cancellationToken)
  {
    var now = clock.GetUtcNow().UtcDateTime;
    var loggedOutAt = new DateTime(now.Ticks - (now.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
    await repository.LogoutAsync(command.UserId, loggedOutAt, cancellationToken).ConfigureAwait(false);
    return true;
  }
}
