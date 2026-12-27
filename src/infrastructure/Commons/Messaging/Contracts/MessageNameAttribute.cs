using MassTransit;

namespace Commons.Messaging.Contracts;

/// <summary>
/// Da a un mensaje un nombre fijo, <c>[spec]:[mensaje]</c>, para que las copias de cada servicio se reconozcan
/// aunque estén en espacios de nombres distintos.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class MessageNameAttribute(string name) : MessageUrnAttribute(name);
