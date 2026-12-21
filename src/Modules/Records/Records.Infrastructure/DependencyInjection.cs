using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using School.Records.Application.Commands.Guardians;
using School.Records.Application.Commands.Staff;
using School.Records.Application.Commands.Students;
using School.Records.Application.Common;
using School.Records.Application.Queries.Staff;
using School.Records.Application.Queries.Students;
using School.Records.Contracts;
using School.Records.Contracts.DTOs;
using School.Records.Infrastructure.Persistence;
using School.Records.Infrastructure.Services;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;

namespace School.Records.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddRecordsModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // DbContext
        var connectionString = configuration.GetConnectionString("Default");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<RecordsDbContext>((sp, options) =>
            {
                options.UseNpgsql(connectionString, npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsHistoryTable("__ef_migrations", "records");
                });
                options.AddInterceptors(sp.GetRequiredService<TenantTransactionInterceptor>());
            });
        }

        services.AddScoped<IRecordsDbContext>(sp => sp.GetRequiredService<RecordsDbContext>());

        // Services
        services.AddSingleton<ISensitiveDataEncryptor, AesSensitiveDataEncryptor>();
        services.AddScoped<IStudentDirectory, StudentDirectoryService>();
        services.AddScoped<IStaffDirectory, StaffDirectoryService>();
        services.AddScoped<IStaffSignatureService, StaffSignatureService>();
        services.AddScoped<IGuardianLinks, GuardianLinksService>();
        services.AddScoped<IRecordsImportService, RecordsImportService>();
        services.AddSingleton<ITransferCertificatePdfGenerator, TransferCertificatePdfGenerator>();

        // Validators
        services.AddScoped<IValidator<CreateStudentCommand>, CreateStudentCommandValidator>();
        services.AddScoped<IValidator<UpdateStudentCommand>, UpdateStudentCommandValidator>();
        services.AddScoped<IValidator<SetStudentElectivesCommand>, SetStudentElectivesCommandValidator>();
        services.AddScoped<IValidator<BulkSetSectionElectivesCommand>, BulkSetSectionElectivesCommandValidator>();
        services.AddScoped<IValidator<IssueCertificateCommand>, IssueCertificateCommandValidator>();
        services.AddScoped<IValidator<LinkGuardianCommand>, LinkGuardianCommandValidator>();
        services.AddScoped<IValidator<CreateStaffCommand>, CreateStaffCommandValidator>();
        services.AddScoped<IValidator<UpdateStaffCommand>, UpdateStaffCommandValidator>();
        services.AddScoped<IValidator<AssignTeacherCommand>, AssignTeacherCommandValidator>();

        // Command Handlers
        services.AddScoped<ICommandHandler<CreateStudentCommand, StudentSummaryDto>, CreateStudentCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateStudentCommand, StudentSummaryDto>, UpdateStudentCommandHandler>();
        services.AddScoped<ICommandHandler<SetStudentElectivesCommand, StudentElectivesDto>, SetStudentElectivesCommandHandler>();
        services.AddScoped<ICommandHandler<BulkSetSectionElectivesCommand, int>, BulkSetSectionElectivesCommandHandler>();
        services.AddScoped<ICommandHandler<IssueCertificateCommand, IssuedCertificateDto>, IssueCertificateCommandHandler>();
        services.AddScoped<ICommandHandler<SoftDeleteStudentCommand, bool>, SoftDeleteStudentCommandHandler>();
        services.AddScoped<ICommandHandler<LinkGuardianCommand, GuardianLinkDto>, LinkGuardianCommandHandler>();
        services.AddScoped<ICommandHandler<ResetGuardianPinCommand, ParentCredentialsDto>, ResetGuardianPinCommandHandler>();
        services.AddScoped<ICommandHandler<RecordConsentCommand, ConsentRecordDto>, RecordConsentCommandHandler>();
        services.AddScoped<ICommandHandler<WithdrawConsentCommand, bool>, WithdrawConsentCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateStudentSensitiveInfoCommand, bool>, UpdateStudentSensitiveInfoCommandHandler>();
        services.AddScoped<ICommandHandler<CreateStaffCommand, StaffDto>, CreateStaffCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateStaffCommand, StaffDto>, UpdateStaffCommandHandler>();
        services.AddScoped<ICommandHandler<AssignTeacherCommand, TeachingAssignmentDto>, AssignTeacherCommandHandler>();
        services.AddScoped<ICommandHandler<RemoveTeachingAssignmentCommand, bool>, RemoveTeachingAssignmentCommandHandler>();
        services.AddScoped<ICommandHandler<SoftDeleteStaffCommand, bool>, SoftDeleteStaffCommandHandler>();
        services.AddScoped<ICommandHandler<IssueStaffCredentialsCommand, StaffCredentialsDto>, IssueStaffCredentialsCommandHandler>();
        services.AddScoped<ICommandHandler<PreviewSectionPromotionCommand, PromotionBatchDto>, PreviewSectionPromotionCommandHandler>();
        services.AddScoped<ICommandHandler<UpdatePromotionBatchDecisionsCommand, PromotionBatchDto>, UpdatePromotionBatchDecisionsCommandHandler>();
        services.AddScoped<ICommandHandler<ExecutePromotionBatchCommand, PromotionExecutionResultDto>, ExecutePromotionBatchCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateStaffPhotoCommand, string>, UpdateStaffPhotoCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateStudentPhotoCommand, string>, UpdateStudentPhotoCommandHandler>();

        // Query Handlers
        services.AddScoped<IQueryHandler<SearchStudentsQuery, List<StudentSummaryDto>>, SearchStudentsQueryHandler>();
        services.AddScoped<IQueryHandler<CountStudentsQuery, int>, CountStudentsQueryHandler>();
        services.AddScoped<IQueryHandler<GetStudentByIdQuery, StudentDetailDto>, GetStudentByIdQueryHandler>();
        services.AddScoped<IQueryHandler<GetStudentElectivesQuery, StudentElectivesDto>, GetStudentElectivesQueryHandler>();
        services.AddScoped<IQueryHandler<GetSectionElectivesQuery, SectionElectivesDto>, GetSectionElectivesQueryHandler>();
        services.AddScoped<IQueryHandler<GetLinkedChildrenForParentQuery, List<LinkedStudentDto>>, GetLinkedChildrenForParentQueryHandler>();
        services.AddScoped<IQueryHandler<GetStudentSensitiveInfoQuery, StudentSensitiveInfoDto>, GetStudentSensitiveInfoQueryHandler>();
        services.AddScoped<IQueryHandler<GetStaffListQuery, List<StaffDetailDto>>, GetStaffListQueryHandler>();
        services.AddScoped<IQueryHandler<GetStaffByIdQuery, StaffDetailDto>, GetStaffByIdQueryHandler>();
        services.AddScoped<IQueryHandler<GetTeachingAssignmentsQuery, List<TeachingAssignmentDto>>, GetTeachingAssignmentsQueryHandler>();
        services.AddScoped<IQueryHandler<GenerateTransferCertificateQuery, byte[]>, GenerateTransferCertificateQueryHandler>();
        services.AddScoped<IQueryHandler<GenerateBonafideCertificateQuery, byte[]>, GenerateBonafideCertificateQueryHandler>();
        services.AddScoped<IQueryHandler<GetCertificateIssuancesQuery, List<IssuedCertificateDto>>, GetCertificateIssuancesQueryHandler>();
        services.AddScoped<IQueryHandler<GetIssuedCertificateDocumentQuery, IssuedCertificateDocumentDto>, GetIssuedCertificateDocumentQueryHandler>();
        services.AddScoped<IQueryHandler<ExportUdiseStudentsQuery, (byte[] CsvBytes, string FileName)>, ExportUdiseStudentsQueryHandler>();

        return services;
    }
}
