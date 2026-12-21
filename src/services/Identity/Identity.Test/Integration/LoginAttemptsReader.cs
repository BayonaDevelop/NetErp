using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Identity.Test.Integration;

internal static class LoginAttemptsReader
{
  public static async Task<List<LoginAttempt>> ReadAsync(CancellationToken cancellationToken)
  {
    var context = SqlServerFixture.CreateContext();
    await using (context.ConfigureAwait(false))
    {
      return await context.LoginAttempts.AsNoTracking().OrderBy(attempt => attempt.Id)
        .ToListAsync(cancellationToken).ConfigureAwait(false);
    }
  }
}
