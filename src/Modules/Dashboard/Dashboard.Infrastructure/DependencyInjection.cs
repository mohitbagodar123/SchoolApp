using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using School.Attendance.Contracts.DTOs;
using School.Dashboard.Application.Commands;
using School.Dashboard.Application.Common;
using School.Dashboard.Application.Queries;
using School.Dashboard.Contracts.DTOs;
using School.Dashboard.Infrastructure.Persistence;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.Tenancy.Contracts.DTOs;

namespace School.Dashboard.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddDashboardModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString("Default");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<DashboardDbContext>((sp, options) =>
            {
                options.UseNpgsql(connectionString, npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsHistoryTable("__ef_migrations", "dashboard");
                });
                options.AddInterceptors(sp.GetRequiredService<TenantTransactionInterceptor>());
            });
        }

        services.AddScoped<IDashboardDbContext>(sp => sp.GetRequiredService<DashboardDbContext>());

        // Validators
        services.AddScoped<IValidator<AssignTeacherCommand>, AssignTeacherCommandValidator>();
        services.AddScoped<IValidator<SuspendSchoolCommand>, SuspendSchoolCommandValidator>();
        services.AddScoped<IValidator<ReactivateSchoolCommand>, ReactivateSchoolCommandValidator>();
        services.AddScoped<IValidator<UpdateSchoolLimitsCommand>, UpdateSchoolLimitsCommandValidator>();
        services.AddScoped<IValidator<ResetPrincipalPasswordCommand>, ResetPrincipalPasswordCommandValidator>();
        services.AddScoped<IValidator<UpdateSchoolBillingCommand>, UpdateSchoolBillingCommandValidator>();
        services.AddScoped<IValidator<RecordSchoolPaymentCommand>, RecordSchoolPaymentCommandValidator>();
        services.AddScoped<IValidator<RecordSchoolExpenseCommand>, RecordSchoolExpenseCommandValidator>();

        // Command Handlers
        services.AddScoped<ICommandHandler<AssignTeacherCommand, TeacherAssignmentDto>, AssignTeacherCommandHandler>();
        services.AddScoped<ICommandHandler<RemoveTeacherAssignmentCommand, bool>, RemoveTeacherAssignmentCommandHandler>();
        services.AddScoped<ICommandHandler<CreateSubstituteGrantCommand, SubstituteGrantDto>, CreateSubstituteGrantCommandHandler>();
        services.AddScoped<ICommandHandler<RevokeSubstituteGrantCommand, bool>, RevokeSubstituteGrantCommandHandler>();
        services.AddScoped<ICommandHandler<SuspendSchoolCommand, bool>, SuspendSchoolCommandHandler>();
        services.AddScoped<ICommandHandler<ReactivateSchoolCommand, bool>, ReactivateSchoolCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateSchoolLimitsCommand, bool>, UpdateSchoolLimitsCommandHandler>();
        services.AddScoped<ICommandHandler<ResetPrincipalPasswordCommand, ResetPrincipalPasswordResultDto>, ResetPrincipalPasswordCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateSchoolBillingCommand, bool>, UpdateSchoolBillingCommandHandler>();
        services.AddScoped<ICommandHandler<RecordSchoolPaymentCommand, SchoolPaymentDto>, RecordSchoolPaymentCommandHandler>();
        services.AddScoped<ICommandHandler<RecordSchoolExpenseCommand, SchoolExpenseDto>, RecordSchoolExpenseCommandHandler>();
        services.AddScoped<ICommandHandler<VoidSchoolExpenseCommand, bool>, VoidSchoolExpenseCommandHandler>();

        // Query Handlers
        services.AddScoped<IQueryHandler<GetSchoolAdminDashboardQuery, SchoolAdminDashboardDto>, GetSchoolAdminDashboardQueryHandler>();
        services.AddScoped<IQueryHandler<GetTeacherAssignmentsQuery, List<TeacherAssignmentDto>>, GetTeacherAssignmentsQueryHandler>();
        services.AddScoped<IQueryHandler<GetSubstituteGrantsQuery, List<SubstituteGrantDto>>, GetSubstituteGrantsQueryHandler>();
        services.AddScoped<IQueryHandler<GetPlatformOverviewQuery, PlatformOverviewDto>, GetPlatformOverviewQueryHandler>();
        services.AddScoped<IQueryHandler<GetPlatformSchoolsQuery, List<PlatformSchoolSummaryDto>>, GetPlatformSchoolsQueryHandler>();
        services.AddScoped<IQueryHandler<GetSchoolPaymentsQuery, List<SchoolPaymentDto>>, GetSchoolPaymentsQueryHandler>();
        services.AddScoped<IQueryHandler<GetPlatformLoginsQuery, List<PlatformLoginEventDto>>, GetPlatformLoginsQueryHandler>();
        services.AddScoped<IQueryHandler<GetSchoolExpensesQuery, List<SchoolExpenseDto>>, GetSchoolExpensesQueryHandler>();
        services.AddScoped<IQueryHandler<GetPrincipalFinancialGrowthQuery, PrincipalFinancialGrowthDto>, GetPrincipalFinancialGrowthQueryHandler>();
        services.AddScoped<IQueryHandler<GetAttendanceTrendQuery, List<DailyAttendanceTrendPointDto>>, GetAttendanceTrendQueryHandler>();

        return services;
    }
}
