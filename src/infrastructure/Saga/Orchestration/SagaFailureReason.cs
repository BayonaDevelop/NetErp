using System.Text.Json.Serialization;

namespace Saga.Orchestration;

[JsonConverter(typeof(JsonStringEnumConverter<SagaFailureReason>))]
public enum SagaFailureReason
{
  Rejected,
  Unavailable,
  Inconsistent
}
