using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using School.Messaging.Application.Commands;
using School.Messaging.Application.Common;
using School.Messaging.Application.Queries;
using School.Messaging.Contracts;
using School.Messaging.Contracts.DTOs;
using School.Messaging.Infrastructure.Persistence;
using School.Messaging.Infrastructure.Services;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;

namespace School.Messaging.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddMessagingModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // DbContext
        var connectionString = configuration.GetConnectionString("Default");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<MessagingDbContext>((sp, options) =>
            {
                options.UseNpgsql(connectionString, npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsHistoryTable("__ef_migrations", "messaging");
                });
                options.AddInterceptors(sp.GetRequiredService<TenantTransactionInterceptor>());
            });
        }

        services.AddScoped<IMessagingDbContext>(sp => sp.GetRequiredService<MessagingDbContext>());

        // Gateways and Services
        services.AddSingleton<ITemplateRenderer, TemplateRenderer>();
        services.AddSingleton<IPushGateway, PushGateway>();
        services.AddSingleton<IEventPublisher, MessagingEventPublisher>();
        services.AddScoped<IAudienceResolver, AudienceResolver>();
        services.AddScoped<IMessagingService, MessagingService>();
        services.AddScoped<IConcernSyncService, ConcernSyncService>();

        // Validators
        services.AddScoped<IValidator<SendNotificationCommand>, SendNotificationCommandValidator>();
        services.AddScoped<IValidator<CreateConcernCommand>, CreateConcernCommandValidator>();
        services.AddScoped<IValidator<AddConcernMessageCommand>, AddConcernMessageCommandValidator>();
        services.AddScoped<IValidator<EscalateConcernCommand>, EscalateConcernCommandValidator>();

        // Command Handlers
        services.AddScoped<ICommandHandler<SendNotificationCommand, NotificationDto>, SendNotificationCommandHandler>();
        services.AddScoped<ICommandHandler<CreateConcernCommand, ConcernDetailDto>, CreateConcernCommandHandler>();
        services.AddScoped<ICommandHandler<AddConcernMessageCommand, ConcernMessageDto>, AddConcernMessageCommandHandler>();
        services.AddScoped<ICommandHandler<EscalateConcernCommand, ConcernDetailDto>, EscalateConcernCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateConcernStatusCommand, ConcernDetailDto>, UpdateConcernStatusCommandHandler>();
        services.AddScoped<ICommandHandler<ScheduleCallbackCommand, ConcernDetailDto>, ScheduleCallbackCommandHandler>();
        services.AddScoped<ICommandHandler<AcknowledgeDeliveryCommand, bool>, AcknowledgeDeliveryCommandHandler>();
        services.AddScoped<ICommandHandler<ReadNotificationCommand, bool>, ReadNotificationCommandHandler>();
        services.AddScoped<ICommandHandler<MarkAllNotificationsReadCommand, int>, MarkAllNotificationsReadCommandHandler>();
        services.AddScoped<ICommandHandler<SubmitDeliveryActionCommand, bool>, SubmitDeliveryActionCommandHandler>();
        services.AddScoped<ICommandHandler<ProcessAbsenceAlertCommand, bool>, ProcessAbsenceAlertCommandHandler>();
        services.AddScoped<ICommandHandler<ProcessAbsenceCorrectionCommand, bool>, ProcessAbsenceCorrectionCommandHandler>();
        services.AddScoped<ICommandHandler<ProcessMarksPublishedCommand, bool>, ProcessMarksPublishedCommandHandler>();
        services.AddScoped<ICommandHandler<ProcessReportCardGeneratedCommand, bool>, ProcessReportCardGeneratedCommandHandler>();
        services.AddScoped<ICommandHandler<DispatchDeliveriesCommand, int>, DispatchDeliveriesCommandHandler>();

        // Query Handlers
        services.AddScoped<IQueryHandler<GetInboxQuery, List<InboxItemDto>>, GetInboxQueryHandler>();
        services.AddScoped<IQueryHandler<GetUnreadCountQuery, UnreadCountDto>, GetUnreadCountQueryHandler>();
        services.AddScoped<IQueryHandler<GetNotificationStatsQuery, NotificationStatsDto>, GetNotificationStatsQueryHandler>();
        services.AddScoped<IQueryHandler<GetMyConcernsQuery, List<ConcernSummaryDto>>, GetMyConcernsQueryHandler>();
        services.AddScoped<IQueryHandler<GetAssignedConcernsQuery, List<ConcernSummaryDto>>, GetAssignedConcernsQueryHandler>();
        services.AddScoped<IQueryHandler<GetConcernDetailQuery, ConcernDetailDto>, GetConcernDetailQueryHandler>();

        return services;
    }
}
