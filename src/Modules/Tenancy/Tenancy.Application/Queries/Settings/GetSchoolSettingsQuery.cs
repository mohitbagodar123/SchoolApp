using Microsoft.EntityFrameworkCore;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Application.Common;
using School.Tenancy.Contracts.DTOs;

namespace School.Tenancy.Application.Queries.Settings;

public record GetSchoolSettingsQuery : IQuery<SchoolSettingsDto>;

public class GetSchoolSettingsQueryHandler : IQueryHandler<GetSchoolSettingsQuery, SchoolSettingsDto>
{
    private readonly ITenancyDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetSchoolSettingsQueryHandler(ITenancyDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<SchoolSettingsDto>> HandleAsync(GetSchoolSettingsQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<SchoolSettingsDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var currentTenantId = tenantId.Value;
        var settings = await _db.SchoolSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == currentTenantId, cancellationToken);

        if (settings is null)
        {
            // Return defaults per TEN-004
            return Result<SchoolSettingsDto>.Success(new SchoolSettingsDto(
                currentTenantId,
                "Daily",
                new TimeSpan(11, 0, 0),
                "Percentage",
                true,
                ["en", "hi"]));
        }

        return Result<SchoolSettingsDto>.Success(new SchoolSettingsDto(
            settings.TenantId,
            settings.AttendanceMode,
            settings.CutOffTime,
            settings.GradingScheme,
            settings.SmsFallbackEnabled,
            settings.SupportedLanguages));
    }
}
