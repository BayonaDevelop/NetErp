using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Saga.Messaging;

namespace Saga.Participation;

public sealed class SagaOperationConfiguration : IEntityTypeConfiguration<SagaOperation>
{
  public void Configure(EntityTypeBuilder<SagaOperation> builder)
  {
    builder.ToTable("SagaOperations", MessagingModelExtensions.Schema);
    builder.HasKey(operation => new { operation.SagaId, operation.Operation });
    builder.Property(operation => operation.Operation).HasMaxLength(100).IsUnicode(false);
    builder.Property(operation => operation.ResourceId).HasMaxLength(64).IsUnicode(false);
  }
}
