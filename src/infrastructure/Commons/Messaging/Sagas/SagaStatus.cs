namespace Commons.Messaging.Sagas;

public static class SagaStatus
{
  public const string Running = nameof(Running);
  public const string Compensating = nameof(Compensating);
  public const string Completed = nameof(Completed);
  public const string Failed = nameof(Failed);
}
