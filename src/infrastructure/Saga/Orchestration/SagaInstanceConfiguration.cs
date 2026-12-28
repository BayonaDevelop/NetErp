using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Saga.Messaging;

namespace Saga.Orchestration;

public sealed class SagaInstanceConfiguration : IEntityTypeConfiguration<SagaInstance>
{
  public void Configure(EntityTypeBuilder<SagaInstance> builder)
  {
    builder.ToTable("SagaInstances", MessagingModelExtensions.Schema);
    builder.HasKey(saga => saga.Id);
    builder.Property(saga => saga.Id).ValueGeneratedNever();
    builder.Property(saga => saga.SagaType).HasMaxLength(100).IsUnicode(false);
    builder.Property(saga => saga.Status).HasMaxLength(20).IsUnicode(false);
    builder.Property(saga => saga.Step).HasMaxLength(100).IsUnicode(false);
    builder.Property(saga => saga.Language).HasMaxLength(10).IsUnicode(false);
    builder.Property(saga => saga.RowVersion).IsRowVersion();
  }
}
