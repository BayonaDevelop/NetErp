using MassTransit;
using Microsoft.EntityFrameworkCore;
using Saga.Orchestration;
using Saga.Participation;
using Wolverine.EntityFrameworkCore;

namespace Saga.Messaging;

public static class MessagingModelExtensions
{
  public const string Schema = "messaging";

  /// <summary>
  /// Tablas de quien orquesta una saga: su estado y el outbox de las dos librerías.
  /// </summary>
  public static ModelBuilder AddSagaOrchestration(this ModelBuilder modelBuilder)
  {
    modelBuilder.ApplyConfiguration(new SagaInstanceConfiguration());
    modelBuilder.AddTransactionalOutboxEntities(entity => entity.Metadata.SetSchema(Schema));
    return modelBuilder.MapWolverineEnvelopeStorage(Schema);
  }

  /// <summary>
  /// Tabla de quien participa en una saga: las operaciones que hizo.
  /// </summary>
  public static ModelBuilder AddSagaParticipation(this ModelBuilder modelBuilder) =>
    modelBuilder.ApplyConfiguration(new SagaOperationConfiguration());
}
