using Microsoft.EntityFrameworkCore;
using School.Messaging.Domain.Entities;

namespace School.Messaging.Application.Common;

public interface IMessagingDbContext
{
    DbSet<Notification> Notifications { get; }
    DbSet<Delivery> Deliveries { get; }
    DbSet<MessageTemplate> MessageTemplates { get; }
    DbSet<Concern> Concerns { get; }
    DbSet<ConcernMessage> ConcernMessages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
