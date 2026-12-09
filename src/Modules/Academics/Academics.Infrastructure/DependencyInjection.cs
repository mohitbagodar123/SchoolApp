using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using School.Academics.Application.Commands;
using School.Academics.Application.Commands.Timetable;
using School.Academics.Application.Common;
using School.Academics.Application.Queries;
using School.Academics.Application.Queries.AdmitCards;
using School.Academics.Application.Queries.ReportCards;
using School.Academics.Application.Queries.Timetable;
using School.Academics.Contracts;
using School.Academics.Contracts.DTOs;
using School.Academics.Infrastructure.Persistence;
using School.Academics.Infrastructure.Services;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;

namespace School.Academics.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddAcademicsModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // DbContext
        var connectionString = configuration.GetConnectionString("Default");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<AcademicsDbContext>((sp, options) =>
            {
                options.UseNpgsql(connectionString, npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsHistoryTable("__ef_migrations", "academics");
                });
                options.AddInterceptors(sp.GetRequiredService<TenantTransactionInterceptor>());
            });
        }

        services.AddScoped<IAcademicsDbContext>(sp => sp.GetRequiredService<AcademicsDbContext>());

        // PDF Generator & External Service
        services.AddSingleton<IReportCardPdfGenerator, QuestPdfReportCardGenerator>();
        services.AddSingleton<IAdmitCardPdfGenerator, QuestPdfAdmitCardGenerator>();
        services.AddScoped<IAcademicsService, AcademicsService>();
        services.AddScoped<ISessionAcademicsService, SessionAcademicsService>();

        // Validators
        services.AddScoped<IValidator<CreateExamCommand>, CreateExamCommandValidator>();
        services.AddScoped<IValidator<AddExamSubjectCommand>, AddExamSubjectCommandValidator>();
        services.AddScoped<IValidator<PublishHomeworkCommand>, PublishHomeworkCommandValidator>();
        services.AddScoped<IValidator<UpsertTimetableSlotCommand>, UpsertTimetableSlotCommandValidator>();
        services.AddScoped<IValidator<UpsertTimetableScheduleCommand>, UpsertTimetableScheduleCommandValidator>();
        services.AddScoped<IValidator<AssignTeacherSubstitutionCommand>, AssignTeacherSubstitutionCommandValidator>();

        // Command Handlers
        services.AddScoped<ICommandHandler<CreateExamCommand, ExamDto>, CreateExamCommandHandler>();
        services.AddScoped<ICommandHandler<AddExamSubjectCommand, ExamSubjectDto>, AddExamSubjectCommandHandler>();
        services.AddScoped<ICommandHandler<CreateOrUpdateGradeScaleCommand, GradeScaleDto>, CreateOrUpdateGradeScaleCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateMarkSheetEntriesCommand, MarksBulkUpdateResultDto>, UpdateMarkSheetEntriesCommandHandler>();
        services.AddScoped<ICommandHandler<SubmitMarkSheetCommand, MarkSheetDto>, SubmitMarkSheetCommandHandler>();
        services.AddScoped<ICommandHandler<ApproveMarkSheetCommand, MarkSheetDto>, ApproveMarkSheetCommandHandler>();
        services.AddScoped<ICommandHandler<PublishMarkSheetCommand, MarkSheetDto>, PublishMarkSheetCommandHandler>();
        services.AddScoped<ICommandHandler<ReopenMarkSheetCommand, MarkSheetDto>, ReopenMarkSheetCommandHandler>();
        services.AddScoped<ICommandHandler<GenerateReportCardsCommand, List<ReportCardSummaryDto>>, GenerateReportCardsCommandHandler>();
        services.AddScoped<ICommandHandler<MarkReportCardReadCommand, bool>, MarkReportCardReadCommandHandler>();
        services.AddScoped<ICommandHandler<PublishHomeworkCommand, HomeworkAssignmentDto>, PublishHomeworkCommandHandler>();
        services.AddScoped<ICommandHandler<MarkHomeworkCompletionCommand, HomeworkAssignmentDto>, MarkHomeworkCompletionCommandHandler>();
        services.AddScoped<ICommandHandler<DispatchHomeworkDiaryDigestCommand, int>, DispatchHomeworkDiaryDigestCommandHandler>();
        services.AddScoped<ICommandHandler<UpsertTimetableSlotCommand, TimetableSlotDto>, UpsertTimetableSlotCommandHandler>();
        services.AddScoped<ICommandHandler<DeleteTimetableSlotCommand, bool>, DeleteTimetableSlotCommandHandler>();
        services.AddScoped<ICommandHandler<UpsertTimetableScheduleCommand, TimetableScheduleProfileDto>, UpsertTimetableScheduleCommandHandler>();
        services.AddScoped<ICommandHandler<ActivateTimetableScheduleCommand, TimetableScheduleProfileDto>, ActivateTimetableScheduleCommandHandler>();
        services.AddScoped<ICommandHandler<DeleteTimetableScheduleCommand, bool>, DeleteTimetableScheduleCommandHandler>();
        services.AddScoped<ICommandHandler<AssignTeacherSubstitutionCommand, TeacherSubstitutionDto>, AssignTeacherSubstitutionCommandHandler>();
        services.AddScoped<ICommandHandler<CancelTeacherSubstitutionCommand, bool>, CancelTeacherSubstitutionCommandHandler>();
        services.AddScoped<ICommandHandler<BulkPublishSessionReportCardsCommand, BulkReportCardResultDto>, BulkPublishSessionReportCardsCommandHandler>();
        services.AddScoped<ICommandHandler<CloneTimetableToYearCommand, CloneTimetableResultDto>, CloneTimetableToYearCommandHandler>();

        // Query Handlers
        services.AddScoped<IQueryHandler<GetExamsQuery, List<ExamDto>>, GetExamsQueryHandler>();
        services.AddScoped<IQueryHandler<GetOrCreateMarkSheetQuery, MarkSheetDto>, GetOrCreateMarkSheetQueryHandler>();
        services.AddScoped<IQueryHandler<GetStudentResultsQuery, List<StudentSubjectResultDto>>, GetStudentResultsQueryHandler>();
        services.AddScoped<IQueryHandler<GetReportCardsQuery, List<ReportCardSummaryDto>>, GetReportCardsQueryHandler>();
        services.AddScoped<IQueryHandler<GetReportCardDownloadQuery, (byte[] FileBytes, string FileName)>, GetReportCardDownloadQueryHandler>();
        services.AddScoped<IQueryHandler<GetSectionReportCardsDataQuery, List<ReportCardDetailDto>>, GetSectionReportCardsDataQueryHandler>();
        services.AddScoped<IQueryHandler<DownloadSectionReportCardsPdfQuery, (byte[] FileBytes, string FileName)>, DownloadSectionReportCardsPdfQueryHandler>();
        services.AddScoped<IQueryHandler<GetHomeworkQuery, List<HomeworkAssignmentDto>>, GetHomeworkQueryHandler>();
        services.AddScoped<IQueryHandler<GetSectionTimetableQuery, List<TimetableSlotDto>>, GetSectionTimetableQueryHandler>();
        services.AddScoped<IQueryHandler<GetTeacherScheduleQuery, List<TimetableSlotDto>>, GetTeacherScheduleQueryHandler>();
        services.AddScoped<IQueryHandler<GetTimetableSchedulesQuery, List<TimetableScheduleProfileDto>>, GetTimetableSchedulesQueryHandler>();
        services.AddScoped<IQueryHandler<GetSubstitutionsQuery, List<TeacherSubstitutionDto>>, GetSubstitutionsQueryHandler>();
        services.AddScoped<IQueryHandler<GetAvailableSubstitutesQuery, List<AvailableSubstituteTeacherDto>>, GetAvailableSubstitutesQueryHandler>();
        services.AddScoped<IQueryHandler<GetAdmitCardDataQuery, List<StudentAdmitCardDto>>, GetAdmitCardDataQueryHandler>();
        services.AddScoped<IQueryHandler<DownloadAdmitCardsPdfQuery, (byte[] FileBytes, string FileName)>, DownloadAdmitCardsPdfQueryHandler>();
        services.AddScoped<IQueryHandler<GetStudentIdCardsDataQuery, List<StudentIdCardDto>>, GetStudentIdCardsDataQueryHandler>();
        services.AddScoped<IQueryHandler<DownloadStudentIdCardsPdfQuery, (byte[] FileBytes, string FileName)>, DownloadStudentIdCardsPdfQueryHandler>();
        services.AddScoped<IQueryHandler<GetSessionReadinessQuery, SessionReadinessDto>, GetSessionReadinessQueryHandler>();
        services.AddScoped<IQueryHandler<GetClassAnnualSummaryQuery, List<SectionAnnualStudentSummaryDto>>, GetClassAnnualSummaryQueryHandler>();

        return services;
    }
}
