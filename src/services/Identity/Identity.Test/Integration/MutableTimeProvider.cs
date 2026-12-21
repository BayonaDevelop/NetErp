namespace Identity.Test.Integration;

public sealed class MutableTimeProvider(DateTimeOffset start) : TimeProvider
{
  private DateTimeOffset _now = start;

  public MutableTimeProvider() : this(new DateTimeOffset(DateTime.UtcNow.Date.AddHours(12), TimeSpan.Zero))
  {
  }

  public override DateTimeOffset GetUtcNow() => _now;

  public void Advance(TimeSpan interval) => _now += interval;
}
