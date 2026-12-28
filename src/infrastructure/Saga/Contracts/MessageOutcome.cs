using System.Text.Json.Serialization;

namespace Saga.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<MessageOutcome>))]
public enum MessageOutcome
{
  Succeeded,
  Rejected,
  Unavailable,
  Failed
}
