using System.Text.Json;
using Saga.Contracts;

namespace Saga.Orchestration;

/// <summary>
/// Estado, datos, fallo y mensajes que toda saga guarda en su <see cref="SagaInstance"/>.
/// </summary>
public abstract class SagaBase<TData>(SagaInstance instance) where TData : class, new()
{
  private readonly List<ISagaMessage> _messages = [];

  public SagaInstance Instance { get; } = instance;

  public Guid Id => Instance.Id;

  public string Step => Instance.Step;

  public string Status => Instance.Status;

  public TData Data { get; private set; } = Deserialize<TData>(instance.Data) ?? new TData();

  public SagaFailure? Failure { get; private set; } = Deserialize<SagaFailure>(instance.Failure);

  public IReadOnlyList<ISagaMessage> Messages => _messages;

  protected void AddMessage(ISagaMessage message) => _messages.Add(message);

  protected void MoveTo(string step, string status, DateTime now, TimeSpan? nextAttemptIn)
  {
    Instance.Step = step;
    Instance.Status = status;
    Instance.Attempts = 0;
    Instance.StepStartedAt = now;
    Instance.NextAttemptAt = now + nextAttemptIn;
  }

  protected void Update(TData data)
  {
    Data = data;
    Instance.Data = JsonSerializer.Serialize(data);
  }

  protected void SetFailure(SagaFailure failure)
  {
    Failure = failure;
    Instance.Failure = JsonSerializer.Serialize(failure);
  }

  protected bool IsIn(string step) => string.Compare(Step, step, StringComparison.Ordinal) == 0;

  private static T? Deserialize<T>(string? json) where T : class =>
    json is null ? null : JsonSerializer.Deserialize<T>(json);
}
