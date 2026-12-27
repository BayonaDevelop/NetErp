namespace Commons.Messaging.Sagas;

public partial class SagaOperation
{
  public Guid SagaId { get; set; }

  public string Operation { get; set; } = string.Empty;

  public string? ResourceId { get; set; }

  public bool IsNew { get; set; }

  public DateTime CreatedAt { get; set; }

  public DateTime? ReleasedAt { get; set; }
}
