using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using School.Academics.Application.Commands;
using School.Academics.Application.Common;
using School.Academics.Application.Queries;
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
        services.AddScoped<IAcademicsService, AcademicsService>();

        // Validators
        services.AddScoped<IValidator<CreateExamCommand>, CreateExamCommandValidator>();
        services.AddScoped<IValidator<AddExamSubjectCommand>, AddExamSubjectCommandValidator>();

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

        // Query Handlers
        services.AddScoped<IQueryHandler<GetExamsQuery, List<ExamDto>>, GetExamsQueryHandler>();
        services.AddScoped<IQueryHandler<GetOrCreateMarkSheetQuery, MarkSheetDto>, GetOrCreateMarkSheetQueryHandler>();
        services.AddScoped<IQueryHandler<GetStudentResultsQuery, List<StudentSubjectResultDto>>, GetStudentResultsQueryHandler>();
        services.AddScoped<IQueryHandler<GetReportCardsQuery, List<ReportCardSummaryDto>>, GetReportCardsQueryHandler>();
        services.AddScoped<IQueryHandler<GetReportCardDownloadQuery, (byte[] FileBytes, string FileName)>, GetReportCardDownloadQueryHandler>();

        return services;
    }
}
