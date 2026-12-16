using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.Tenancy.Application.Commands.Academic;
using School.Tenancy.Application.Commands.Imports;
using School.Tenancy.Application.Commands.Platform;
using School.Tenancy.Application.Commands.Settings;
using School.Tenancy.Application.Common;
using School.Tenancy.Application.Queries.Academic;
using School.Tenancy.Application.Queries.Imports;
using School.Tenancy.Application.Queries.Platform;
using School.Tenancy.Application.Queries.Settings;
using School.Tenancy.Contracts;
using School.Tenancy.Contracts.DTOs;
using School.Tenancy.Infrastructure.Persistence;
using School.Tenancy.Infrastructure.Services;

namespace School.Tenancy.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddTenancyModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // DbContext
        var connectionString = configuration.GetConnectionString("Default");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<TenancyDbContext>((sp, options) =>
            {
                options.UseNpgsql(connectionString, npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsHistoryTable("__ef_migrations", "tenancy");
                });
                options.AddInterceptors(sp.GetRequiredService<TenantTransactionInterceptor>());
            });
        }

        services.AddScoped<ITenancyDbContext>(sp => sp.GetRequiredService<TenancyDbContext>());

        // Services
        services.AddScoped<ICsvImportParser, CsvImportParser>();
        services.AddScoped<ITenantService, TenantService>();
        services.AddScoped<ISchoolSettingsService, SchoolSettingsService>();
        services.AddScoped<ISchoolSignatureService, SchoolSignatureService>();
        services.AddScoped<ISubjectDirectory, SubjectDirectoryService>();
        services.AddScoped<ISchoolStructureDirectory, SchoolStructureDirectory>();

        // Validators
        services.AddScoped<IValidator<CreateSchoolCommand>, CreateSchoolCommandValidator>();
        services.AddScoped<IValidator<SuspendSchoolCommand>, SuspendSchoolCommandValidator>();
        services.AddScoped<IValidator<CreateAcademicYearCommand>, CreateAcademicYearCommandValidator>();
        services.AddScoped<IValidator<CreateClassRoomCommand>, CreateClassRoomCommandValidator>();
        services.AddScoped<IValidator<CreateSectionCommand>, CreateSectionCommandValidator>();
        services.AddScoped<IValidator<CreateSubjectCommand>, CreateSubjectCommandValidator>();
        services.AddScoped<IValidator<SetClassSubjectsCommand>, SetClassSubjectsCommandValidator>();
        services.AddScoped<IValidator<UpdateSchoolSettingsCommand>, UpdateSchoolSettingsCommandValidator>();
        services.AddScoped<IValidator<UpdateStaffAttendanceSettingsCommand>, UpdateStaffAttendanceSettingsCommandValidator>();
        services.AddScoped<IValidator<UploadImportFileCommand>, UploadImportFileCommandValidator>();

        // Command Handlers
        services.AddScoped<ICommandHandler<CreateSchoolCommand, OnboardSchoolResultDto>, CreateSchoolCommandHandler>();
        services.AddScoped<ICommandHandler<SuspendSchoolCommand, bool>, SuspendSchoolCommandHandler>();
        services.AddScoped<ICommandHandler<ReactivateSchoolCommand, bool>, ReactivateSchoolCommandHandler>();
        services.AddScoped<ICommandHandler<CreateAcademicYearCommand, AcademicYearDto>, CreateAcademicYearCommandHandler>();
        services.AddScoped<ICommandHandler<SetCurrentAcademicYearCommand, bool>, SetCurrentAcademicYearCommandHandler>();
        services.AddScoped<ICommandHandler<CreateClassRoomCommand, ClassRoomDto>, CreateClassRoomCommandHandler>();
        services.AddScoped<ICommandHandler<CreateSectionCommand, SectionDto>, CreateSectionCommandHandler>();
        services.AddScoped<ICommandHandler<CreateSubjectCommand, SubjectDto>, CreateSubjectCommandHandler>();
        services.AddScoped<ICommandHandler<SetClassSubjectsCommand, List<ClassSubjectDto>>, SetClassSubjectsCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateSchoolSettingsCommand, SchoolSettingsDto>, UpdateSchoolSettingsCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateStaffAttendanceSettingsCommand, StaffAttendanceSettingsDto>, UpdateStaffAttendanceSettingsCommandHandler>();
        services.AddScoped<ICommandHandler<UploadImportFileCommand, ImportJobDto>, UploadImportFileCommandHandler>();
        services.AddScoped<ICommandHandler<CommitImportCommand, CommitImportResultDto>, CommitImportCommandHandler>();

        // Query Handlers
        services.AddScoped<IQueryHandler<GetSchoolsListQuery, List<SchoolDto>>, GetSchoolsListQueryHandler>();
        services.AddScoped<IQueryHandler<GetSchoolByIdQuery, SchoolDto>, GetSchoolByIdQueryHandler>();
        services.AddScoped<IQueryHandler<GetAcademicYearsQuery, List<AcademicYearDto>>, GetAcademicYearsQueryHandler>();
        services.AddScoped<IQueryHandler<GetClassesWithSectionsQuery, List<ClassRoomDto>>, GetClassesWithSectionsQueryHandler>();
        services.AddScoped<IQueryHandler<GetSubjectsQuery, List<SubjectDto>>, GetSubjectsQueryHandler>();
        services.AddScoped<IQueryHandler<GetClassSubjectsQuery, List<ClassSubjectDto>>, GetClassSubjectsQueryHandler>();
        services.AddScoped<IQueryHandler<GetSchoolSettingsQuery, SchoolSettingsDto>, GetSchoolSettingsQueryHandler>();
        services.AddScoped<IQueryHandler<GetStaffAttendanceSettingsQuery, StaffAttendanceSettingsDto>, GetStaffAttendanceSettingsQueryHandler>();
        services.AddScoped<IQueryHandler<GetImportJobStatusQuery, ImportJobDto>, GetImportJobStatusQueryHandler>();

        return services;
    }
}
