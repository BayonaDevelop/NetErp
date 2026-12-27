using System.Text.Json.Serialization;

namespace Company.Application.Registration.Saga;

[JsonConverter(typeof(JsonStringEnumConverter<SagaFailureReason>))]
public enum SagaFailureReason
{
  Rejected,
  Unavailable,
  Inconsistent
}
