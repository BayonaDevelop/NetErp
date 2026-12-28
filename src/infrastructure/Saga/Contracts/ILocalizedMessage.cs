using MassTransit;

namespace Saga.Contracts;

/// <summary>
/// Su nombre dentro de los mensajes es fijo, igual que el de <see cref="ISagaMessage"/>.
/// </summary>
[MessageUrn("Commons.Messaging.Contracts:ILocalizedMessage")]
public interface ILocalizedMessage : ISagaMessage
{
  string Language { get; }
}
