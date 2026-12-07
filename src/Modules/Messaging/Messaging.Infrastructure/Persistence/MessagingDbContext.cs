using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using School.Messaging.Application.Common;
using School.Messaging.Domain.Entities;
using School.SharedKernel.MultiTenancy;

namespace School.Messaging.Infrastructure.Persistence;

public class MessagingDbContext : DbContext, IMessagingDbContext
{
    private readonly ITenantContext _tenantContext;

    public MessagingDbContext(DbContextOptions<MessagingDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Delivery> Deliveries => Set<Delivery>();
    public DbSet<MessageTemplate> MessageTemplates => Set<MessageTemplate>();
    public DbSet<Concern> Concerns => Set<Concern>();
    public DbSet<ConcernMessage> ConcernMessages => Set<ConcernMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("messaging");

        // Notification
        modelBuilder.Entity<Notification>(b =>
        {
            b.ToTable("notifications");
            b.HasKey(n => n.Id);
            b.Property(n => n.Title).HasMaxLength(80).IsRequired();
            b.Property(n => n.Body).HasMaxLength(500).IsRequired();
            b.Property(n => n.SenderRole).HasMaxLength(50).IsRequired();
            b.Property(n => n.Type).HasConversion<int>().IsRequired();
            b.Property(n => n.Priority).HasConversion<int>().IsRequired();
            b.Property(n => n.AudienceType).HasConversion<int>().IsRequired();
            b.Property(n => n.Status).HasConversion<int>().IsRequired();
            b.Property(n => n.TargetRoute).HasMaxLength(256);
            b.Property(n => n.Metadata)
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => string.IsNullOrWhiteSpace(v)
                        ? new Dictionary<string, string>()
                        : JsonSerializer.Deserialize<Dictionary<string, string>>(v, (JsonSerializerOptions?)null) ?? new Dictionary<string, string>())
                .Metadata.SetValueComparer(new ValueComparer<Dictionary<string, string>>(
                    (c1, c2) => c1 != null && c2 != null && c1.Count == c2.Count && !c1.Except(c2).Any(),
                    c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.Key.GetHashCode(), v.Value.GetHashCode())),
                    c => new Dictionary<string, string>(c)));

            b.HasIndex(n => new { n.TenantId, n.Status, n.CreatedAt });

            b.HasQueryFilter(n => n.TenantId == _tenantContext.TenantId);
        });

        // Delivery
        modelBuilder.Entity<Delivery>(b =>
        {
            b.ToTable("deliveries");
            b.HasKey(d => d.Id);
            b.Property(d => d.RecipientType).HasMaxLength(50).IsRequired();
            b.Property(d => d.Channel).HasConversion<int>().IsRequired();
            b.Property(d => d.Destination).HasMaxLength(256).IsRequired();
            b.Property(d => d.Language).HasMaxLength(10).IsRequired();
            b.Property(d => d.Status).HasConversion<int>().IsRequired();
            b.Property(d => d.DedupeKey).HasMaxLength(256).IsRequired();
            b.Property(d => d.ProviderMessageId).HasMaxLength(128);
            b.Property(d => d.ErrorCode).HasMaxLength(64);
            b.Property(d => d.ActionResponse).HasMaxLength(64);

            b.HasOne(d => d.Notification)
                .WithMany(n => n.Deliveries)
                .HasForeignKey(d => d.NotificationId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(d => new { d.TenantId, d.DedupeKey }).IsUnique();
            b.HasIndex(d => new { d.TenantId, d.Status, d.NextAttemptAt });
            b.HasIndex(d => new { d.TenantId, d.RecipientId, d.CreatedAt });

            b.HasQueryFilter(d => d.TenantId == _tenantContext.TenantId);
        });

        // MessageTemplate
        modelBuilder.Entity<MessageTemplate>(b =>
        {
            b.ToTable("message_templates");
            b.HasKey(t => t.Id);
            b.Property(t => t.TemplateKey).HasMaxLength(64).IsRequired();
            b.Property(t => t.Language).HasMaxLength(10).IsRequired();
            b.Property(t => t.ContentPattern).HasMaxLength(500).IsRequired();

            b.HasIndex(t => new { t.TenantId, t.TemplateKey, t.Language });

            b.HasQueryFilter(t => t.TenantId == _tenantContext.TenantId);
        });

        var stringListComparer = new ValueComparer<List<string>>(
            (c1, c2) => c1 != null && c2 != null && c1.SequenceEqual(c2),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
            c => c.ToList());

        // Concern
        modelBuilder.Entity<Concern>(b =>
        {
            b.ToTable("concerns");
            b.HasKey(c => c.Id);
            b.Property(c => c.TicketNumber).HasMaxLength(24).IsRequired();
            b.Property(c => c.RecipientType).HasConversion<int>().IsRequired();
            b.Property(c => c.Category).HasConversion<int>().IsRequired();
            b.Property(c => c.Priority).HasConversion<int>().IsRequired();
            b.Property(c => c.Status).HasConversion<int>().IsRequired();
            b.Property(c => c.Subject).HasMaxLength(160).IsRequired();
            b.Property(c => c.Description).HasMaxLength(2000).IsRequired();
            b.Property(c => c.EscalationReason).HasMaxLength(500);
            b.Property(c => c.CallbackMode).HasConversion<int?>();
            b.Property(c => c.PreferredCallbackSlot).HasMaxLength(64);
            b.Property(c => c.CallbackNotes).HasMaxLength(300);
            b.Property(c => c.AttachmentUrls)
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => string.IsNullOrWhiteSpace(v)
                        ? new List<string>()
                        : JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>())
                .HasColumnType("jsonb")
                .Metadata.SetValueComparer(stringListComparer);

            b.HasIndex(c => new { c.TenantId, c.OperationId }).IsUnique();
            b.HasIndex(c => new { c.TenantId, c.TicketNumber }).IsUnique();
            b.HasIndex(c => new { c.TenantId, c.SubmittedByUserId, c.CreatedAt });
            b.HasIndex(c => new { c.TenantId, c.Status, c.AssignedStaffUserId });

            b.HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
        });

        // ConcernMessage
        modelBuilder.Entity<ConcernMessage>(b =>
        {
            b.ToTable("concern_messages");
            b.HasKey(m => m.Id);
            b.Property(m => m.SenderRole).HasMaxLength(32).IsRequired();
            b.Property(m => m.SenderDisplayName).HasMaxLength(120).IsRequired();
            b.Property(m => m.Body).HasMaxLength(2000).IsRequired();
            b.Property(m => m.AttachmentUrls)
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => string.IsNullOrWhiteSpace(v)
                        ? new List<string>()
                        : JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>())
                .HasColumnType("jsonb")
                .Metadata.SetValueComparer(stringListComparer);

            b.HasOne(m => m.Concern)
                .WithMany(c => c.Messages)
                .HasForeignKey(m => m.ConcernId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(m => new { m.TenantId, m.OperationId }).IsUnique();
            b.HasIndex(m => new { m.TenantId, m.ConcernId, m.CreatedAt });

            b.HasQueryFilter(m => m.TenantId == _tenantContext.TenantId);
        });

        School.SharedKernel.Data.ModelBuilderExtensions.ApplyXminRowVersion(modelBuilder);
    }
}
