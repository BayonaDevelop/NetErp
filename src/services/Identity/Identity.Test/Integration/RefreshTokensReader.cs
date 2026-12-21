using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Identity.Test.Integration;

internal static class RefreshTokensReader
{
  public static async Task<List<RefreshToken>> ReadAsync(CancellationToken cancellationToken)
  {
    var context = SqlServerFixture.CreateContext();
    await using (context.ConfigureAwait(false))
    {
      return await context.RefreshTokens.AsNoTracking().OrderBy(token => token.Id)
        .ToListAsync(cancellationToken).ConfigureAwait(false);
    }
  }
}
