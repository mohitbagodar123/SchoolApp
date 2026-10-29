using Microsoft.EntityFrameworkCore;
using School.Messaging.Domain.Entities;

namespace School.Messaging.Application.Common;

public interface IMessagingDbContext
{
    DbSet<Notification> Notifications { get; }
    DbSet<Delivery> Deliveries { get; }
    DbSet<SmsLedger> SmsLedgers { get; }
    DbSet<MessageTemplate> MessageTemplates { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
