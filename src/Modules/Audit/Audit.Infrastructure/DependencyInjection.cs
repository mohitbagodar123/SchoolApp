using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using School.Audit.Application.Commands;
using School.Audit.Application.Common;
using School.Audit.Application.Queries;
using School.Audit.Contracts;
using School.Audit.Contracts.DTOs;
using School.Audit.Infrastructure.Persistence;
using School.Audit.Infrastructure.Services;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;

namespace School.Audit.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddAuditModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString("Default");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<AuditDbContext>((sp, options) =>
            {
                options.UseNpgsql(connectionString, npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsHistoryTable("__ef_migrations", "audit");
                });
                options.AddInterceptors(sp.GetRequiredService<TenantTransactionInterceptor>());
            });
        }

        services.AddScoped<IAuditDbContext>(sp => sp.GetRequiredService<AuditDbContext>());
        services.AddScoped<IAuditWriter, AuditWriter>();
        services.AddScoped<IPlatformAuditReader, PlatformAuditReader>();

        // Validators
        services.AddScoped<IValidator<RecordAuditEntryCommand>, RecordAuditEntryCommandValidator>();

        // Handlers
        services.AddScoped<ICommandHandler<RecordAuditEntryCommand, Guid>, RecordAuditEntryCommandHandler>();
        services.AddScoped<IQueryHandler<GetAuditLogsQuery, List<AuditLogDto>>, GetAuditLogsQueryHandler>();

        return services;
    }
}
