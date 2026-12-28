using Identity.Application.Security;

namespace Identity.Test.Unit;

[TestFixture]
[Category("FR-010")]
public sealed class LockoutPolicyTests
{
  private static readonly DateTime Start = new(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);

  [TestCase(new int[0], TestName = "NoFailuresDoNotLock")]
  [TestCase(new[] { 0, 1 }, TestName = "TwoFailuresDoNotLock")]
  [TestCase(new[] { 0, 6, 12 }, TestName = "ThreeFailuresInMoreThanTenMinutesDoNotLock")]
  [TestCase(new[] { 0, 5, 10 }, TestName = "AFailureExactlyTenMinutesOldDoesNotCount")]
  public void IsNotLocked(int[] failureMinutes)
  {
    var failures = CreateFailures(failureMinutes);

    Assert.That(LockoutPolicy.IsLocked(failures, failures.DefaultIfEmpty(Start).Max()), Is.False);
  }

  [TestCase(new[] { 0, 0, 0 }, TestName = "SimultaneousFailuresLock")]
  [TestCase(new[] { 0, 4, 9 }, TestName = "ThreeFailuresWithinTenMinutesLock")]
  [TestCase(new[] { 9, 0, 4 }, TestName = "TheOrderOfTheFailuresDoesNotMatter")]
  public void IsLockedForTenMinutesFromTheThirdFailure(int[] failureMinutes)
  {
    var failures = CreateFailures(failureMinutes);
    var end = failures.Max().AddMinutes(10);

    Assert.Multiple(() =>
    {
      Assert.That(LockoutPolicy.IsLocked(failures, failures.Max()), Is.True);
      Assert.That(LockoutPolicy.IsLocked(failures, end.AddSeconds(-1)), Is.True);
      Assert.That(LockoutPolicy.IsLocked(failures, end), Is.False);
    });
  }

  [Test]
  public void ReadsEnoughHistoryToFindTheFirstFailureOfALock() =>
    Assert.That(LockoutPolicy.Window, Is.EqualTo(2 * LockoutPolicy.LockDuration));

  private static List<DateTime> CreateFailures(int[] minutes) => [.. minutes.Select(minute => Start.AddMinutes(minute))];
}
