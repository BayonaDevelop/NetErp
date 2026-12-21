using Identity.Application.Session;

namespace Identity.Test.Unit;

[TestFixture]
public sealed class LockoutPolicyTests
{
  private static readonly DateTime Start = new(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);

  [TestCase(new[] { 0, 1, 2 }, 2, true)]
  [TestCase(new[] { 0, 1, 2 }, 11, true)]
  [TestCase(new[] { 0, 1, 2 }, 12, false)]
  [TestCase(new[] { 0, 1, 2, 13 }, 13, false)]
  [TestCase(new[] { 0, 9, 12 }, 12, false)]
  [TestCase(new[] { 0, 1 }, 2, false)]
  [TestCase(new int[0], 0, false)]
  public void DecidesTheLockFromTheFailures(int[] failureMinutes, int nowMinute, bool locked)
  {
    List<DateTime> failures = [.. failureMinutes.Select(minute => Start.AddMinutes(minute))];

    Assert.That(LockoutPolicy.IsLocked(failures, Start.AddMinutes(nowMinute)), Is.EqualTo(locked));
  }

  [Test]
  public void LockLastsExactlyTenMinutesFromTheThirdFailure()
  {
    List<DateTime> failures = [Start, Start, Start];

    Assert.Multiple(() =>
    {
      Assert.That(LockoutPolicy.IsLocked(failures, Start.AddMinutes(10).AddSeconds(-1)), Is.True);
      Assert.That(LockoutPolicy.IsLocked(failures, Start.AddMinutes(10)), Is.False);
    });
  }

  [Test]
  public void ReadsOnlyTheLastTwentyMinutes() =>
    Assert.That(LockoutPolicy.Window, Is.EqualTo(TimeSpan.FromMinutes(20)));
}
