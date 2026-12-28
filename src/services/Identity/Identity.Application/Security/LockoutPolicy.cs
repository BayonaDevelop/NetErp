namespace Identity.Application.Security;

public static class LockoutPolicy
{
  public const int MaximumFailures = 3;

  public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(10);

  public static readonly TimeSpan Window = TimeSpan.FromMinutes(20);

  public static bool IsLocked(IReadOnlyCollection<DateTime> failuresAfterLastSuccess, DateTime now)
  {
    if (failuresAfterLastSuccess.Count < MaximumFailures)
    {
      return false;
    }

    var latest = failuresAfterLastSuccess.Max();
    var failuresInPeriod = failuresAfterLastSuccess.Count(failure => failure > latest - LockDuration);
    return now - latest < LockDuration && failuresInPeriod >= MaximumFailures;
  }
}
