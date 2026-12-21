using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using School.Fees.Application.Commands;
using School.Fees.Application.Common;
using School.Fees.Application.Queries;
using School.Fees.Contracts;
using School.Fees.Contracts.DTOs;
using School.Fees.Infrastructure.Persistence;
using School.Fees.Infrastructure.Services;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;

namespace School.Fees.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFeesModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString("Default");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<FeesDbContext>((sp, options) =>
            {
                options.UseNpgsql(connectionString, npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsHistoryTable("__ef_migrations", "fees");
                });
                options.AddInterceptors(sp.GetRequiredService<TenantTransactionInterceptor>());
            });
        }

        services.AddScoped<IFeesDbContext>(sp => sp.GetRequiredService<FeesDbContext>());
        services.AddScoped<IFeeDuesService, FeeDuesService>();
        services.AddScoped<IFeeCollectionAnalyticsService, FeeCollectionAnalyticsService>();
        services.AddSingleton<IFeeReceiptPdfGenerator, QuestPdfFeeReceiptGenerator>();

        // Validators
        services.AddScoped<IValidator<CreateFeeStructureCommand>, CreateFeeStructureCommandValidator>();
        services.AddScoped<IValidator<UpdateFeeStructureCommand>, UpdateFeeStructureCommandValidator>();
        services.AddScoped<IValidator<CreateStudentInvoiceCommand>, CreateStudentInvoiceCommandValidator>();
        services.AddScoped<IValidator<RecordOfflineFeePaymentCommand>, RecordOfflineFeePaymentCommandValidator>();
        services.AddScoped<IValidator<RecordAdvanceFeeCommand>, RecordAdvanceFeeCommandValidator>();
        services.AddScoped<IValidator<ApplyStudentCreditToInvoiceCommand>, ApplyStudentCreditToInvoiceCommandValidator>();
        services.AddScoped<IValidator<OpenCashCounterSessionCommand>, OpenCashCounterSessionCommandValidator>();
        services.AddScoped<IValidator<CloseCashCounterSessionCommand>, CloseCashCounterSessionCommandValidator>();
        services.AddScoped<IValidator<SubmitUpiUtrCommand>, SubmitUpiUtrCommandValidator>();
        services.AddScoped<IValidator<VerifyUpiPaymentCommand>, VerifyUpiPaymentCommandValidator>();

        // Command Handlers
        services.AddScoped<ICommandHandler<CreateFeeStructureCommand, FeeStructureDto>, CreateFeeStructureCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateFeeStructureCommand, FeeStructureDto>, UpdateFeeStructureCommandHandler>();
        services.AddScoped<ICommandHandler<DeleteFeeStructureCommand, bool>, DeleteFeeStructureCommandHandler>();
        services.AddScoped<ICommandHandler<GenerateInvoicesForSectionCommand, List<FeeInvoiceDto>>, GenerateInvoicesForSectionCommandHandler>();
        services.AddScoped<ICommandHandler<GenerateInvoicesForClassCommand, List<FeeInvoiceDto>>, GenerateInvoicesForClassCommandHandler>();
        services.AddScoped<ICommandHandler<CreateStudentInvoiceCommand, FeeInvoiceDto>, CreateStudentInvoiceCommandHandler>();
        services.AddScoped<ICommandHandler<InitiateUpiPaymentCommand, UpiPaymentIntentDto>, InitiateUpiPaymentCommandHandler>();
        services.AddScoped<ICommandHandler<RecordOfflineFeePaymentCommand, FeeInvoiceDto>, RecordOfflineFeePaymentCommandHandler>();
        services.AddScoped<ICommandHandler<ProcessFeeWebhookCommand, FeeInvoiceDto>, ProcessFeeWebhookCommandHandler>();
        services.AddScoped<ICommandHandler<DispatchFeeRemindersCommand, int>, DispatchFeeRemindersCommandHandler>();
        services.AddScoped<ICommandHandler<ApplyOverdueLateFeesCommand, ApplyLateFeesResultDto>, ApplyOverdueLateFeesCommandHandler>();
        services.AddScoped<ICommandHandler<RecordAdvanceFeeCommand, StudentFeeCreditEntryDto>, RecordAdvanceFeeCommandHandler>();
        services.AddScoped<ICommandHandler<ApplyStudentCreditToInvoiceCommand, FeeInvoiceDto>, ApplyStudentCreditToInvoiceCommandHandler>();
        services.AddScoped<ICommandHandler<OpenCashCounterSessionCommand, CashCounterSessionDto>, OpenCashCounterSessionCommandHandler>();
        services.AddScoped<ICommandHandler<CloseCashCounterSessionCommand, CashCounterSessionDto>, CloseCashCounterSessionCommandHandler>();
        services.AddScoped<ICommandHandler<SubmitUpiUtrCommand, FeePaymentDto>, SubmitUpiUtrCommandHandler>();
        services.AddScoped<ICommandHandler<VerifyUpiPaymentCommand, FeeInvoiceDto>, VerifyUpiPaymentCommandHandler>();

        // Query Handlers
        services.AddScoped<IQueryHandler<GetFeeStructuresQuery, List<FeeStructureDto>>, GetFeeStructuresQueryHandler>();
        services.AddScoped<IQueryHandler<GetFeeInvoicesQuery, List<FeeInvoiceDto>>, GetFeeInvoicesQueryHandler>();
        services.AddScoped<IQueryHandler<GetClassFeeSummariesQuery, List<ClassFeeSummaryDto>>, GetClassFeeSummariesQueryHandler>();
        services.AddScoped<IQueryHandler<GetFeeSummaryQuery, FeeSummaryDto>, GetFeeSummaryQueryHandler>();
        services.AddScoped<IQueryHandler<GetFeeReceiptDownloadQuery, (byte[] FileBytes, string FileName)>, GetFeeReceiptDownloadQueryHandler>();
        services.AddScoped<IQueryHandler<GetStudentFeeCreditQuery, StudentFeeCreditSummaryDto>, GetStudentFeeCreditQueryHandler>();
        services.AddScoped<IQueryHandler<GetActiveCashCounterSessionQuery, CashCounterSessionDto?>, GetActiveCashCounterSessionQueryHandler>();
        services.AddScoped<IQueryHandler<GetCashCounterSessionsQuery, List<CashCounterSessionDto>>, GetCashCounterSessionsQueryHandler>();
        services.AddScoped<IQueryHandler<GetPendingUpiVerificationsQuery, List<PendingUpiVerificationDto>>, GetPendingUpiVerificationsQueryHandler>();

        return services;
    }
}
