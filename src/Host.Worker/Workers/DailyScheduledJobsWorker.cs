using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using School.Academics.Application.Commands;
using School.Fees.Application.Commands;
using School.Messaging.Application.Commands;
using School.Messaging.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.Tenancy.Contracts;

namespace School.Host.Worker.Workers;

/// <summary>
/// Runs scheduled IST daily jobs across active schools:
/// - HW-003: Daily Homework Diary batched digest at/after 15:30 IST
/// - FEE-004: Automated Fee Dues Reminders (3 days prior) at/after 09:00 IST
/// </summary>
public class DailyScheduledJobsWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DailyScheduledJobsWorker> _logger;
    private readonly HashSet<(DateOnly Date, Guid TenantId)> _homeworkDigestRan = [];
    private readonly HashSet<(DateOnly Date, Guid TenantId)> _feeReminderRan = [];
    private DateTimeOffset _lastConcernSlaRun = DateTimeOffset.MinValue;

    public DailyScheduledJobsWorker(IServiceProvider serviceProvider, ILogger<DailyScheduledJobsWorker> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var istZone = ResolveIstTimeZone();
        _logger.LogInformation("DailyScheduledJobsWorker started (IST timezone: {Tz}).", istZone.Id);

        // Initial small delay so OutboxProcessorWorker logs first on cold start
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var nowIst = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, istZone);
                var todayIst = DateOnly.FromDateTime(nowIst.DateTime);
                var timeIst = nowIst.TimeOfDay;

                await RunDueJobsForActiveTenantsAsync(todayIst, timeIst, stoppingToken);

                if (DateTimeOffset.UtcNow - _lastConcernSlaRun >= TimeSpan.FromHours(1))
                {
                    using var slaScope = _serviceProvider.CreateScope();
                    var concernSync = slaScope.ServiceProvider.GetRequiredService<IConcernSyncService>();
                    await concernSync.ProcessConcernSlaAsync(stoppingToken);
                    _lastConcernSlaRun = DateTimeOffset.UtcNow;
                }
            }
            catch (PostgresException pgEx) when (pgEx.SqlState == PostgresErrorCodes.UndefinedTable)
            {
                _logger.LogDebug("Skipping scheduled jobs until database tables are initialized ({Table}).", pgEx.MessageText);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Error in DailyScheduledJobsWorker iteration.");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }

    private async Task RunDueJobsForActiveTenantsAsync(DateOnly todayIst, TimeSpan timeIst, CancellationToken ct)
    {
        var runHomeworkDigest = timeIst >= new TimeSpan(15, 30, 0);
        var runFeeReminders = timeIst >= new TimeSpan(9, 0, 0);

        List<Guid> activeSchoolIds;
        using (var listScope = _serviceProvider.CreateScope())
        {
            var tenantService = listScope.ServiceProvider.GetRequiredService<ITenantService>();
            var schools = await tenantService.GetAllSchoolsAsync(ct);
            activeSchoolIds = schools
                .Where(s => string.Equals(s.Status, "Active", StringComparison.OrdinalIgnoreCase))
                .Select(s => s.Id)
                .ToList();
        }

        foreach (var tenantId in activeSchoolIds)
        {
            using (var dispatchScope = _serviceProvider.CreateScope())
            {
                dispatchScope.ServiceProvider.GetRequiredService<TenantContext>().SetTenantId(tenantId);
                var dispatcher = dispatchScope.ServiceProvider.GetRequiredService<ICommandHandler<DispatchDeliveriesCommand, int>>();
                await dispatcher.HandleAsync(new DispatchDeliveriesCommand(100), ct);
            }

            if (runHomeworkDigest && !_homeworkDigestRan.Contains((todayIst, tenantId)))
            {
                using var jobScope = _serviceProvider.CreateScope();
                jobScope.ServiceProvider.GetRequiredService<TenantContext>().SetTenantId(tenantId);
                var handler = jobScope.ServiceProvider.GetRequiredService<ICommandHandler<DispatchHomeworkDiaryDigestCommand, int>>();
                var res = await handler.HandleAsync(new DispatchHomeworkDiaryDigestCommand(todayIst), ct);
                if (res.IsSuccess)
                {
                    _homeworkDigestRan.Add((todayIst, tenantId));
                    if (res.Value > 0)
                    {
                        _logger.LogInformation("HW-003 queued {Count} daily diary digest(s) for tenant {TenantId}", res.Value, tenantId);
                    }
                }
            }

            if (runFeeReminders && !_feeReminderRan.Contains((todayIst, tenantId)))
            {
                using var jobScope = _serviceProvider.CreateScope();
                jobScope.ServiceProvider.GetRequiredService<TenantContext>().SetTenantId(tenantId);
                var handler = jobScope.ServiceProvider.GetRequiredService<ICommandHandler<DispatchFeeRemindersCommand, int>>();
                var res = await handler.HandleAsync(new DispatchFeeRemindersCommand(DaysAhead: 3), ct);
                if (res.IsSuccess)
                {
                    _feeReminderRan.Add((todayIst, tenantId));
                    if (res.Value > 0)
                    {
                        _logger.LogInformation("FEE-004 queued {Count} fee due reminder(s) for tenant {TenantId}", res.Value, tenantId);
                    }
                }
            }
        }
    }

    private static TimeZoneInfo ResolveIstTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
        }
    }
}
