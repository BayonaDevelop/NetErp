using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using MassTransit;
using Wolverine.Runtime.Interop.MassTransit;

namespace Commons.Messaging.Wolverine;

/// <summary>
/// Wolverine nombra los mensajes por su espacio de nombres; MassTransit solo los reconoce por el nombre fijo.
/// </summary>
internal static class MessageNameSerialization
{
  public static void Configure(IMassTransitInterop interop) =>
    interop.UseSystemTextJsonForSerialization(options =>
      options.TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { WriteMessageName } });

  private static void WriteMessageName(JsonTypeInfo type)
  {
    if (!type.Type.IsAssignableTo(typeof(MassTransitEnvelope)))
    {
      return;
    }

    var name = JsonNamingPolicy.CamelCase.ConvertName(nameof(MassTransitEnvelope.MessageType));
    var property = type.Properties.Single(item => string.Compare(item.Name, name, StringComparison.Ordinal) == 0);
    property.Get = envelope => new[] { MessageUrn.ForTypeString(((MassTransitEnvelope)envelope).Body!.GetType()) };
  }
}
