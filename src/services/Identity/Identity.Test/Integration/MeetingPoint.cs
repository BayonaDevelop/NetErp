namespace Identity.Test.Integration;

/// <summary>
/// Retiene a quienes llegan hasta que están todos, para que continúen a la vez.
/// </summary>
internal sealed class MeetingPoint(int participants)
{
  private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

  private readonly TaskCompletionSource _everyoneArrived = new(TaskCreationOptions.RunContinuationsAsynchronously);
  private int _arrivals;

  public async Task WaitForEveryoneAsync(CancellationToken cancellationToken)
  {
    if (Interlocked.Increment(ref _arrivals) == participants)
    {
      _everyoneArrived.SetResult();
    }

    await _everyoneArrived.Task.WaitAsync(Timeout, cancellationToken).ConfigureAwait(false);
  }
}
