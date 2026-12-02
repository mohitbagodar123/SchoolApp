using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace School.SharedKernel.Outbox;

public class OutboxEntityConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("outbox", "platform");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.EventType)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(x => x.Payload)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(x => x.Queue)
            .HasMaxLength(64)
            .HasDefaultValue("default")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.Error)
            .HasMaxLength(2048);

        // Indices for high performance polling by Hangfire
        builder.HasIndex(x => new { x.Queue, x.CreatedAt })
            .HasFilter("\"ProcessedAt\" IS NULL")
            .HasDatabaseName("ix_platform_outbox_unprocessed");
    }
}
