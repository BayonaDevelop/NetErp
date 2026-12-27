using System.Text.Json;

namespace Commons.Messaging;

public static class QueueNames
{
  public static string For(Type messageType, string prefix) =>
    $"{prefix}{JsonNamingPolicy.KebabCaseLower.ConvertName(messageType.Name)}";
}
