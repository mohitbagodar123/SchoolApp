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
using School.Attendance.Infrastructure.Services;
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
        services.AddScoped<IStaffAttendanceSummaryService, StaffAttendanceSummaryService>();

        // Validators
        services.AddScoped<IValidator<SubmitAttendanceSessionCommand>, SubmitAttendanceSessionCommandValidator>();
        services.AddScoped<IValidator<UpdateAttendanceEntryCommand>, UpdateAttendanceEntryCommandValidator>();
        services.AddScoped<IValidator<CreateAttendanceEditRequestCommand>, CreateAttendanceEditRequestCommandValidator>();
        services.AddScoped<IValidator<SubmitLeaveRequestCommand>, SubmitLeaveRequestCommandValidator>();
        services.AddScoped<IValidator<DecideLeaveRequestCommand>, DecideLeaveRequestCommandValidator>();
        services.AddScoped<IValidator<SyncPushCommand>, SyncPushCommandValidator>();
        services.AddScoped<IValidator<StaffCheckInCommand>, StaffCheckInCommandValidator>();

        // Command Handlers
        services.AddScoped<ICommandHandler<SubmitAttendanceSessionCommand, AttendanceSessionDto>, SubmitAttendanceSessionCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateAttendanceEntryCommand, AttendanceEntryDto>, UpdateAttendanceEntryCommandHandler>();
        services.AddScoped<ICommandHandler<CreateAttendanceEditRequestCommand, AttendanceEditRequestDto>, CreateAttendanceEditRequestCommandHandler>();
        services.AddScoped<ICommandHandler<DecideAttendanceEditRequestCommand, AttendanceEditRequestDto>, DecideAttendanceEditRequestCommandHandler>();
        services.AddScoped<ICommandHandler<SubmitLeaveRequestCommand, LeaveRequestDto>, SubmitLeaveRequestCommandHandler>();
        services.AddScoped<ICommandHandler<DecideLeaveRequestCommand, LeaveRequestDto>, DecideLeaveRequestCommandHandler>();
        services.AddScoped<ICommandHandler<SyncPushCommand, SyncPushResponseDto>, SyncPushCommandHandler>();
        services.AddScoped<ICommandHandler<StaffCheckInCommand, StaffCheckInResponseDto>, StaffCheckInCommandHandler>();
        services.AddScoped<ICommandHandler<StaffCheckOutCommand, StaffAttendanceRecordDto>, StaffCheckOutCommandHandler>();
        services.AddScoped<ICommandHandler<SubmitStaffOverrideRequestCommand, StaffOverrideRequestDto>, SubmitStaffOverrideRequestCommandHandler>();
        services.AddScoped<ICommandHandler<DecideStaffOverrideRequestCommand, StaffOverrideRequestDto>, DecideStaffOverrideRequestCommandHandler>();
        services.AddScoped<ICommandHandler<ManualMarkStaffAttendanceCommand, StaffAttendanceRecordDto>, ManualMarkStaffAttendanceCommandHandler>();
        services.AddScoped<ICommandHandler<SubmitStaffLeaveCommand, StaffLeaveRequestDto>, SubmitStaffLeaveCommandHandler>();
        services.AddScoped<ICommandHandler<DecideStaffLeaveCommand, StaffLeaveRequestDto>, DecideStaffLeaveCommandHandler>();
        services.AddScoped<ICommandHandler<UpsertSchoolHolidayCommand, SchoolHolidayDto>, UpsertSchoolHolidayCommandHandler>();
        services.AddScoped<ICommandHandler<RolloverStaffLeaveBalancesCommand, LeaveRolloverResultDto>, RolloverStaffLeaveBalancesCommandHandler>();
        services.AddScoped<ICommandHandler<CreateSchoolEventCommand, SchoolEventDto>, CreateSchoolEventCommandHandler>();
        services.AddScoped<ICommandHandler<DeleteSchoolEventCommand, bool>, DeleteSchoolEventCommandHandler>();

        // Query Handlers
        services.AddScoped<IQueryHandler<GetOrCreateAttendanceSessionQuery, AttendanceSessionDto>, GetOrCreateAttendanceSessionQueryHandler>();
        services.AddScoped<IQueryHandler<GetStudentAttendanceHistoryQuery, StudentAttendanceSummaryDto>, GetStudentAttendanceHistoryQueryHandler>();
        services.AddScoped<IQueryHandler<GetClassAttendanceReportQuery, ClassAttendanceReportDto>, GetClassAttendanceReportQueryHandler>();
        services.AddScoped<IQueryHandler<GetDefaultersReportQuery, List<DefaulterStudentDto>>, GetDefaultersReportQueryHandler>();
        services.AddScoped<IQueryHandler<GetMissingAttendanceReportQuery, List<MissingAttendanceSectionDto>>, GetMissingAttendanceReportQueryHandler>();
        services.AddScoped<IQueryHandler<GetAttendanceEditRequestsQuery, List<AttendanceEditRequestDto>>, GetAttendanceEditRequestsQueryHandler>();
        services.AddScoped<IQueryHandler<GetLeaveRequestsQuery, List<LeaveRequestDto>>, GetLeaveRequestsQueryHandler>();
        services.AddScoped<IQueryHandler<SyncPullQuery, SyncPullResponseDto<AttendanceEntryDto>>, SyncPullQueryHandler>();
        services.AddScoped<IQueryHandler<GetMyStaffAttendanceTodayQuery, StaffAttendanceRecordDto?>, GetMyStaffAttendanceTodayQueryHandler>();
        services.AddScoped<IQueryHandler<GetMyStaffAttendanceHistoryQuery, List<StaffAttendanceRecordDto>>, GetMyStaffAttendanceHistoryQueryHandler>();
        services.AddScoped<IQueryHandler<GetDailyStaffPresenceBoardQuery, StaffPresenceBoardDto>, GetDailyStaffPresenceBoardQueryHandler>();
        services.AddScoped<IQueryHandler<GetStaffOverrideRequestsQuery, List<StaffOverrideRequestDto>>, GetStaffOverrideRequestsQueryHandler>();
        services.AddScoped<IQueryHandler<GetStaffLeaveRequestsQuery, List<StaffLeaveRequestDto>>, GetStaffLeaveRequestsQueryHandler>();
        services.AddScoped<IQueryHandler<GetSchoolHolidaysQuery, List<SchoolHolidayDto>>, GetSchoolHolidaysQueryHandler>();
        services.AddScoped<IQueryHandler<GetSchoolCalendarQuery, List<SchoolCalendarItemDto>>, GetSchoolCalendarQueryHandler>();

        return services;
    }
}
