using Microsoft.EntityFrameworkCore;
using School.Identity.Application.Common;
using School.Identity.Domain.Entities;
using School.SharedKernel.MultiTenancy;

namespace School.Identity.Infrastructure.Persistence;

public class IdentityDbContext : DbContext, IIdentityDbContext
{
    public IdentityDbContext(DbContextOptions<IdentityDbContext> options)
        : base(options)
    {
    }

    public IdentityDbContext(DbContextOptions<IdentityDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _ = tenantContext;
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<DeviceSession> DeviceSessions => Set<DeviceSession>();
    public DbSet<DeviceToken> DeviceTokens => Set<DeviceToken>();
    public DbSet<OtpChallenge> OtpChallenges => Set<OtpChallenge>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("identity");

        // User Configuration
        modelBuilder.Entity<User>(b =>
        {
            b.ToTable("users", "identity");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Mobile).HasMaxLength(32).IsRequired();
            b.HasIndex(x => x.Mobile).IsUnique();
            b.Property(x => x.Email).HasMaxLength(256);
            b.HasIndex(x => x.Email).IsUnique().HasFilter("\"Email\" IS NOT NULL");
            b.Property(x => x.PasswordHash).HasMaxLength(512);
            b.Property(x => x.RowVersion).IsRowVersion();
        });

        // Membership Configuration
        modelBuilder.Entity<Membership>(b =>
        {
            b.ToTable("memberships", "identity");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Role).HasMaxLength(64).IsRequired();
            b.Property(x => x.Status).HasMaxLength(32).HasDefaultValue(MembershipStatus.Active).IsRequired();
            b.HasIndex(x => new { x.UserId, x.TenantId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.Role });
        });

        // DeviceSession Configuration
        modelBuilder.Entity<DeviceSession>(b =>
        {
            b.ToTable("device_sessions", "identity");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.RefreshTokenHash).HasMaxLength(128).IsRequired();
            b.HasIndex(x => x.RefreshTokenHash).IsUnique();
            b.HasIndex(x => x.FamilyId);
            b.HasIndex(x => new { x.UserId, x.IsRevoked });
        });

        // DeviceToken Configuration
        modelBuilder.Entity<DeviceToken>(b =>
        {
            b.ToTable("device_tokens", "identity");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Token).HasMaxLength(512).IsRequired();
            b.Property(x => x.Platform).HasMaxLength(32).IsRequired();
            b.Property(x => x.DeviceName).HasMaxLength(128).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.UserId, x.IsActive });
            b.HasIndex(x => new { x.TenantId, x.UserId, x.Token }).IsUnique();
        });

        // OtpChallenge Configuration
        modelBuilder.Entity<OtpChallenge>(b =>
        {
            b.ToTable("otp_challenges", "identity");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Mobile).HasMaxLength(32).IsRequired();
            b.Property(x => x.OtpHash).HasMaxLength(128).IsRequired();
            b.Property(x => x.Salt).HasMaxLength(64).IsRequired();
            b.Property(x => x.IpAddress).HasMaxLength(64);
            b.Property(x => x.RowVersion).IsRowVersion();
            b.HasIndex(x => new { x.Mobile, x.ExpiresAt });
        });

        // Identity lookup spans pre-login, token refresh, and school-switching across tenants,
        // so individual handlers filter explicitly by UserId / TenantId rather than a global TenantContext filter.
        School.SharedKernel.Data.ModelBuilderExtensions.ApplyXminRowVersion(modelBuilder);
    }
}
