using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using School.Attendance.Application.Commands;
using School.Attendance.Application.Common;
using School.Attendance.Application.Queries;
using School.Attendance.Application.Services;
using School.Attendance.Contracts;
using School.Attendance.Contracts.DTOs;
using School.Attendance.Infrastructure.Persistence;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;

namespace School.Attendance.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddAttendanceModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // DbContext
        var connectionString = configuration.GetConnectionString("Default");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<AttendanceDbContext>((sp, options) =>
            {
                options.UseNpgsql(connectionString, npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsHistoryTable("__ef_migrations", "attendance");
                });
                options.AddInterceptors(sp.GetRequiredService<TenantTransactionInterceptor>());
            });
        }

        services.AddScoped<IAttendanceDbContext>(sp => sp.GetRequiredService<AttendanceDbContext>());

        // Services
        services.AddScoped<IAttendanceService, AttendanceService>();

        // Validators
        services.AddScoped<IValidator<SubmitAttendanceSessionCommand>, SubmitAttendanceSessionCommandValidator>();
        services.AddScoped<IValidator<UpdateAttendanceEntryCommand>, UpdateAttendanceEntryCommandValidator>();
        services.AddScoped<IValidator<CreateAttendanceEditRequestCommand>, CreateAttendanceEditRequestCommandValidator>();
        services.AddScoped<IValidator<SubmitLeaveRequestCommand>, SubmitLeaveRequestCommandValidator>();
        services.AddScoped<IValidator<DecideLeaveRequestCommand>, DecideLeaveRequestCommandValidator>();
        services.AddScoped<IValidator<SyncPushCommand>, SyncPushCommandValidator>();

        // Command Handlers
        services.AddScoped<ICommandHandler<SubmitAttendanceSessionCommand, AttendanceSessionDto>, SubmitAttendanceSessionCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateAttendanceEntryCommand, AttendanceEntryDto>, UpdateAttendanceEntryCommandHandler>();
        services.AddScoped<ICommandHandler<CreateAttendanceEditRequestCommand, AttendanceEditRequestDto>, CreateAttendanceEditRequestCommandHandler>();
        services.AddScoped<ICommandHandler<DecideAttendanceEditRequestCommand, AttendanceEditRequestDto>, DecideAttendanceEditRequestCommandHandler>();
        services.AddScoped<ICommandHandler<SubmitLeaveRequestCommand, LeaveRequestDto>, SubmitLeaveRequestCommandHandler>();
        services.AddScoped<ICommandHandler<DecideLeaveRequestCommand, LeaveRequestDto>, DecideLeaveRequestCommandHandler>();
        services.AddScoped<ICommandHandler<SyncPushCommand, SyncPushResponseDto>, SyncPushCommandHandler>();

        // Query Handlers
        services.AddScoped<IQueryHandler<GetOrCreateAttendanceSessionQuery, AttendanceSessionDto>, GetOrCreateAttendanceSessionQueryHandler>();
        services.AddScoped<IQueryHandler<GetStudentAttendanceHistoryQuery, StudentAttendanceSummaryDto>, GetStudentAttendanceHistoryQueryHandler>();
        services.AddScoped<IQueryHandler<GetClassAttendanceReportQuery, ClassAttendanceReportDto>, GetClassAttendanceReportQueryHandler>();
        services.AddScoped<IQueryHandler<GetDefaultersReportQuery, List<DefaulterStudentDto>>, GetDefaultersReportQueryHandler>();
        services.AddScoped<IQueryHandler<GetMissingAttendanceReportQuery, List<MissingAttendanceSectionDto>>, GetMissingAttendanceReportQueryHandler>();
        services.AddScoped<IQueryHandler<GetAttendanceEditRequestsQuery, List<AttendanceEditRequestDto>>, GetAttendanceEditRequestsQueryHandler>();
        services.AddScoped<IQueryHandler<GetLeaveRequestsQuery, List<LeaveRequestDto>>, GetLeaveRequestsQueryHandler>();
        services.AddScoped<IQueryHandler<SyncPullQuery, SyncPullResponseDto<AttendanceEntryDto>>, SyncPullQueryHandler>();

        return services;
    }
}
