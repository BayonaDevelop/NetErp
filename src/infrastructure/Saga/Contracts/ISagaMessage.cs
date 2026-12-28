using MassTransit;

namespace Saga.Contracts;

/// <summary>
/// MassTransit escribe el nombre de esta interfaz en cada mensaje. Es fijo, para que el contenido no dependa del
/// espacio de nombres.
/// </summary>
[MessageUrn("Commons.Messaging.Contracts:ISagaMessage")]
public interface ISagaMessage
{
  Guid SagaId { get; }
}
