using System.Data.Common;

namespace Commons.ExceptionHandlers;

internal static class DatabaseFailure
{
  public static bool IsCauseOf(Exception exception)
  {
    for (var current = exception; current is not null; current = current.InnerException)
    {
      if (current is DbException)
      {
        return true;
      }
    }

    return false;
  }
}
