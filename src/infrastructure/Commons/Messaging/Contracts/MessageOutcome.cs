using System.Text.Json.Serialization;

namespace Commons.Messaging.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<MessageOutcome>))]
public enum MessageOutcome
{
  Succeeded,
  Rejected,
  Unavailable,
  Failed
}
