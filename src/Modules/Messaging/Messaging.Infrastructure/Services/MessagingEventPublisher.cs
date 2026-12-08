using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using School.Academics.Contracts.Events;
using School.Attendance.Contracts.Events;
using School.Messaging.Application.Commands;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;

namespace School.Messaging.Infrastructure.Services;

public class MessagingEventPublisher : IEventPublisher
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<MessagingEventPublisher> _logger;

    public MessagingEventPublisher(IServiceProvider serviceProvider, ILogger<MessagingEventPublisher> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task PublishAsync(string eventType, string payload, Guid? tenantId, CancellationToken cancellationToken = default)
    {
        using var scope = _serviceProvider.CreateScope();
        var sp = scope.ServiceProvider;
        var tenantContext = sp.GetRequiredService<TenantContext>();
        var systemScope = sp.GetRequiredService<ISystemScope>();

        if (tenantId.HasValue && tenantId.Value != Guid.Empty)
        {
            tenantContext.SetTenantId(tenantId.Value);
        }

        using var sysScope = tenantContext.HasTenant
            ? null
            : systemScope.Begin($"Outbox event dispatch: {eventType}");

        try
        {
            switch (eventType)
            {
                case nameof(AbsenceRecordedEvent):
                    {
                        var evt = JsonSerializer.Deserialize<AbsenceRecordedEvent>(payload);
                        if (evt != null)
                        {
                            var handler = sp.GetRequiredService<ICommandHandler<ProcessAbsenceAlertCommand, bool>>();
                            await handler.HandleAsync(new ProcessAbsenceAlertCommand(
                                evt.TenantId,
                                evt.StudentId,
                                evt.Date,
                                evt.Period), cancellationToken);
                        }
                        break;
                    }

                case nameof(AbsenceCorrectedEvent):
                    {
                        var evt = JsonSerializer.Deserialize<AbsenceCorrectedEvent>(payload);
                        if (evt != null && evt.NewStatus.Equals("Present", StringComparison.OrdinalIgnoreCase))
                        {
                            var handler = sp.GetRequiredService<ICommandHandler<ProcessAbsenceCorrectionCommand, bool>>();
                            await handler.HandleAsync(new ProcessAbsenceCorrectionCommand(
                                evt.TenantId,
                                evt.StudentId,
                                evt.Date,
                                evt.Period), cancellationToken);
                        }
                        break;
                    }

                case nameof(MarksPublishedEvent):
                    {
                        var evt = JsonSerializer.Deserialize<MarksPublishedEvent>(payload);
                        if (evt != null)
                        {
                            var handler = sp.GetRequiredService<ICommandHandler<ProcessMarksPublishedCommand, bool>>();
                            await handler.HandleAsync(new ProcessMarksPublishedCommand(
                                evt.TenantId,
                                evt.ExamId,
                                evt.SectionId,
                                evt.PublishedByUserId), cancellationToken);
                        }
                        break;
                    }

                case nameof(ReportCardGeneratedEvent):
                    {
                        var evt = JsonSerializer.Deserialize<ReportCardGeneratedEvent>(payload);
                        if (evt != null)
                        {
                            var handler = sp.GetRequiredService<ICommandHandler<ProcessReportCardGeneratedCommand, bool>>();
                            await handler.HandleAsync(new ProcessReportCardGeneratedCommand(
                                evt.TenantId,
                                evt.ReportCardId,
                                evt.StudentId,
                                "Student",
                                Guid.Empty,
                                "Term Evaluation"), cancellationToken);
                        }
                        break;
                    }
            }

            // After processing an event into deliveries, trigger delivery dispatcher
            var dispatcher = sp.GetRequiredService<ICommandHandler<DispatchDeliveriesCommand, int>>();
            await dispatcher.HandleAsync(new DispatchDeliveriesCommand(50), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to dispatch outbox event {EventType}", eventType);
            throw;
        }
    }
}
