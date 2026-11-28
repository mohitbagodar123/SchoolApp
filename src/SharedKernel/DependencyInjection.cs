using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using School.SharedKernel.CQRS;
using School.SharedKernel.CQRS.Idempotency;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;

namespace School.SharedKernel;

public static class DependencyInjection
{
    public static IServiceCollection AddSharedKernel(this IServiceCollection services, IConfiguration? configuration = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Multi-tenancy
        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());
        services.AddScoped<SystemScope>();
        services.AddScoped<ISystemScope>(sp => sp.GetRequiredService<SystemScope>());
        services.AddScoped<TenantTransactionInterceptor>();

        // CQRS Pipeline Dispatchers
        services.AddScoped<ICommandDispatcher, DefaultCommandDispatcher>();
        services.AddScoped<IQueryDispatcher, DefaultQueryDispatcher>();

        // Idempotency Store (in-memory default, persistent implementation registered by host)
        services.AddSingleton<IIdempotencyStore, InMemoryIdempotencyStore>();

        // Outbox DbContext & Services
        var outboxConnectionString = configuration?.GetConnectionString("SystemScope")
            ?? configuration?.GetConnectionString("Default");

        if (!string.IsNullOrWhiteSpace(outboxConnectionString))
        {
            services.AddDbContext<PlatformOutboxDbContext>(options =>
                options.UseNpgsql(outboxConnectionString, npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsHistoryTable("__ef_migrations", "platform");
                }));
        }

        services.AddScoped<IOutboxWriter, EfCoreOutboxWriter>();
        services.AddScoped<IOutboxProcessor, OutboxProcessor>();

        return services;
    }
}
