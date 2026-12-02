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
    public DbSet<SmsLedger> SmsLedgers => Set<SmsLedger>();
    public DbSet<MessageTemplate> MessageTemplates => Set<MessageTemplate>();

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

        // SmsLedger
        modelBuilder.Entity<SmsLedger>(b =>
        {
            b.ToTable("sms_ledgers");
            b.HasKey(l => l.Id);
            b.Property(l => l.YearMonth).HasMaxLength(7).IsRequired();

            b.HasIndex(l => new { l.TenantId, l.YearMonth }).IsUnique();

            b.HasQueryFilter(l => l.TenantId == _tenantContext.TenantId);
        });

        // MessageTemplate
        modelBuilder.Entity<MessageTemplate>(b =>
        {
            b.ToTable("message_templates");
            b.HasKey(t => t.Id);
            b.Property(t => t.TemplateKey).HasMaxLength(64).IsRequired();
            b.Property(t => t.DltTemplateId).HasMaxLength(32).IsRequired();
            b.Property(t => t.DltPrincipalEntityId).HasMaxLength(32).IsRequired();
            b.Property(t => t.DltHeaderId).HasMaxLength(10).IsRequired();
            b.Property(t => t.Language).HasMaxLength(10).IsRequired();
            b.Property(t => t.ContentPattern).HasMaxLength(500).IsRequired();

            b.HasIndex(t => new { t.TenantId, t.TemplateKey, t.Language });

            b.HasQueryFilter(t => t.TenantId == _tenantContext.TenantId);
        });

        School.SharedKernel.Data.ModelBuilderExtensions.ApplyXminRowVersion(modelBuilder);
    }
}
