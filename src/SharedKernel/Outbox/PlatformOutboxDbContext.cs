using Microsoft.EntityFrameworkCore;

namespace School.SharedKernel.Outbox;

public class PlatformOutboxDbContext : DbContext
{
    public PlatformOutboxDbContext(DbContextOptions<PlatformOutboxDbContext> options)
        : base(options)
    {
    }

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("platform");
        modelBuilder.ApplyConfiguration(new OutboxEntityConfiguration());
    }
}
