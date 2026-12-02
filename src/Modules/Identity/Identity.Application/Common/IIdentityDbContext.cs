using Microsoft.EntityFrameworkCore;
using School.Identity.Domain.Entities;

namespace School.Identity.Application.Common;

public interface IIdentityDbContext
{
    DbSet<User> Users { get; }
    DbSet<Membership> Memberships { get; }
    DbSet<DeviceSession> DeviceSessions { get; }
    DbSet<DeviceToken> DeviceTokens { get; }
    DbSet<OtpChallenge> OtpChallenges { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
