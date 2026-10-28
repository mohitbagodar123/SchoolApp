using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Application.Common;
using School.Tenancy.Contracts.DTOs;
using School.Tenancy.Domain.Entities;

namespace School.Tenancy.Application.Commands.Settings;

public record UpdateSchoolSettingsCommand(
    string AttendanceMode,
    TimeSpan CutOffTime,
    string GradingScheme,
    bool SmsFallbackEnabled,
    List<string> SupportedLanguages) : ICommand<SchoolSettingsDto>;

public class UpdateSchoolSettingsCommandValidator : AbstractValidator<UpdateSchoolSettingsCommand>
{
    public UpdateSchoolSettingsCommandValidator()
    {
        RuleFor(x => x.AttendanceMode).NotEmpty().Must(m => m is "Daily" or "PeriodWise")
            .WithMessage("Attendance mode must be 'Daily' or 'PeriodWise'.");
        RuleFor(x => x.CutOffTime).NotEmpty();
        RuleFor(x => x.GradingScheme).NotEmpty();
        RuleFor(x => x.SupportedLanguages).NotEmpty().Must(l => l.Count > 0)
            .WithMessage("At least one supported language is required.");
    }
}

public class UpdateSchoolSettingsCommandHandler : ICommandHandler<UpdateSchoolSettingsCommand, SchoolSettingsDto>
{
    private readonly ITenancyDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<UpdateSchoolSettingsCommandHandler> _logger;

    public UpdateSchoolSettingsCommandHandler(
        ITenancyDbContext db,
        ITenantContext tenantContext,
        ILogger<UpdateSchoolSettingsCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<Result<SchoolSettingsDto>> HandleAsync(UpdateSchoolSettingsCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<SchoolSettingsDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var currentTenantId = tenantId.Value;
        var settings = await _db.SchoolSettings
            .FirstOrDefaultAsync(s => s.TenantId == currentTenantId, cancellationToken);

        if (settings is null)
        {
            settings = new SchoolSettings
            {
                TenantId = currentTenantId
            };
            _db.SchoolSettings.Add(settings);
        }

        settings.Update(
            command.AttendanceMode,
            command.CutOffTime,
            command.GradingScheme,
            command.SmsFallbackEnabled,
            command.SupportedLanguages);

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Updated school settings for tenant {TenantId}. CutOff: {CutOffTime}, Mode: {Mode}",
            currentTenantId, settings.CutOffTime, settings.AttendanceMode);

        return Result<SchoolSettingsDto>.Success(new SchoolSettingsDto(
            settings.TenantId,
            settings.AttendanceMode,
            settings.CutOffTime,
            settings.GradingScheme,
            settings.SmsFallbackEnabled,
            settings.SupportedLanguages));
    }
}
