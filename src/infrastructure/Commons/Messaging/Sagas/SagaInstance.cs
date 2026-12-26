namespace Commons.Messaging.Sagas;

public partial class SagaInstance
{
  public Guid Id { get; set; }

  public string SagaType { get; set; } = string.Empty;

  public string Status { get; set; } = SagaStatus.Running;

  public string Step { get; set; } = string.Empty;

  public string? Data { get; set; }

  public string? Failure { get; set; }

  public string Language { get; set; } = string.Empty;

  public int Attempts { get; set; }

  public DateTime CreatedAt { get; set; }

  public DateTime StepStartedAt { get; set; }

  public DateTime? NextAttemptAt { get; set; }

  public byte[] RowVersion { get; set; } = [];
}
