using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using School.Payroll.Application.Commands;
using School.Payroll.Application.Common;
using School.Payroll.Application.Queries;
using School.Payroll.Contracts;
using School.Payroll.Contracts.DTOs;
using School.Payroll.Infrastructure.Persistence;
using School.Payroll.Infrastructure.Services;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;

namespace School.Payroll.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPayrollModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString("Default");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<PayrollDbContext>((sp, options) =>
            {
                options.UseNpgsql(connectionString, npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsHistoryTable("__ef_migrations", "payroll");
                });
                options.AddInterceptors(sp.GetRequiredService<TenantTransactionInterceptor>());
            });
        }

        services.AddScoped<IPayrollDbContext>(sp => sp.GetRequiredService<PayrollDbContext>());
        services.AddScoped<IPayrollAnalyticsService, PayrollAnalyticsService>();
        services.AddScoped<IPayslipPdfGenerator, QuestPdfPayslipGenerator>();

        // Validators
        services.AddScoped<IValidator<UpsertStaffSalaryStructureCommand>, UpsertStaffSalaryStructureCommandValidator>();

        // Command Handlers
        services.AddScoped<ICommandHandler<UpsertStaffSalaryStructureCommand, StaffSalaryStructureDto>, UpsertStaffSalaryStructureCommandHandler>();
        services.AddScoped<ICommandHandler<GeneratePayrollRunCommand, PayrollRunDetailDto>, GeneratePayrollRunCommandHandler>();
        services.AddScoped<ICommandHandler<AdjustPayrollLineItemCommand, PayrollLineItemDto>, AdjustPayrollLineItemCommandHandler>();
        services.AddScoped<ICommandHandler<FinalizePayrollRunCommand, PayrollRunSummaryDto>, FinalizePayrollRunCommandHandler>();

        // Query Handlers
        services.AddScoped<IQueryHandler<GetSalaryStructuresQuery, List<StaffSalaryStructureDto>>, GetSalaryStructuresQueryHandler>();
        services.AddScoped<IQueryHandler<GetPayrollRunsQuery, List<PayrollRunSummaryDto>>, GetPayrollRunsQueryHandler>();
        services.AddScoped<IQueryHandler<GetPayrollRunDetailQuery, PayrollRunDetailDto>, GetPayrollRunDetailQueryHandler>();
        services.AddScoped<IQueryHandler<ExportPayrollCsvQuery, byte[]>, ExportPayrollCsvQueryHandler>();
        services.AddScoped<IQueryHandler<GeneratePayslipPdfQuery, byte[]>, GeneratePayslipPdfQueryHandler>();

        return services;
    }
}
