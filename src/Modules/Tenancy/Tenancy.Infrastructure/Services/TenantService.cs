using Microsoft.EntityFrameworkCore;
using School.SharedKernel.MultiTenancy;
using School.Tenancy.Application.Common;
using School.Tenancy.Contracts;
using School.Tenancy.Contracts.DTOs;
using School.Tenancy.Domain.Entities;
using SchoolEntity = School.Tenancy.Domain.Entities.School;

namespace School.Tenancy.Infrastructure.Services;

public class TenantService : ITenantService
{
    private readonly ITenancyDbContext _db;
    private readonly ISystemScope _systemScope;

    public TenantService(ITenancyDbContext db, ISystemScope systemScope)
    {
        _db = db;
        _systemScope = systemScope;
    }

    public async Task<bool> IsTenantActiveAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Check if tenant is active");

        var school = await _db.Schools
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == tenantId, cancellationToken);

        return school is not null && school.IsActive;
    }

    public async Task<SchoolDto?> GetSchoolByIdAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Get school metadata by tenant ID");

        var school = await _db.Schools
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == tenantId, cancellationToken);

        if (school is null)
        {
            return null;
        }

        return MapToDto(school);
    }

    public async Task<List<SchoolDto>> GetAllSchoolsAsync(CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Get all schools across platform");

        var schools = await _db.Schools
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);

        return schools.Select(MapToDto).ToList();
    }

    private static SchoolDto MapToDto(SchoolEntity s) => new(
        s.Id,
        s.Name,
        s.Code,
        s.Board,
        s.TimeZone,
        s.Languages,
        s.Status,
        s.SuspensionReason,
        s.MaxStudents,
        s.ContactEmail,
        s.ContactMobile,
        s.CreatedAt,
        s.PaymentMode,
        s.PaymentStatus,
        s.SubscriptionPlan,
        s.BillingCycle,
        s.SubscriptionAmount,
        s.LastPaymentDate,
        s.NextDueDate,
        s.PaymentReference,
        s.BillingNotes);

    public async Task<bool> UpdateSchoolLimitsAsync(Guid schoolId, int? maxStudents, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Update school limits via system scope");

        var school = await _db.Schools.FirstOrDefaultAsync(s => s.Id == schoolId, cancellationToken);
        if (school is null) return false;

        var targetMax = maxStudents ?? school.MaxStudents;
        school.UpdateLimits(targetMax);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SuspendSchoolAsync(Guid schoolId, string reason, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Suspend school via system scope");

        var school = await _db.Schools.FirstOrDefaultAsync(s => s.Id == schoolId, cancellationToken);
        if (school is null) return false;

        school.Suspend(reason);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ReactivateSchoolAsync(Guid schoolId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Reactivate school via system scope");

        var school = await _db.Schools.FirstOrDefaultAsync(s => s.Id == schoolId, cancellationToken);
        if (school is null) return false;

        school.Reactivate();
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> UpdateSchoolBillingAsync(
        Guid schoolId,
        string paymentMode,
        string paymentStatus,
        string subscriptionPlan,
        string billingCycle,
        decimal subscriptionAmount,
        DateOnly? lastPaymentDate,
        DateOnly? nextDueDate,
        string? paymentReference,
        string? billingNotes,
        CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Update school billing via system scope");

        var school = await _db.Schools.FirstOrDefaultAsync(s => s.Id == schoolId, cancellationToken);
        if (school is null) return false;

        school.UpdateBilling(
            paymentMode,
            paymentStatus,
            subscriptionPlan,
            billingCycle,
            subscriptionAmount,
            lastPaymentDate,
            nextDueDate,
            paymentReference,
            billingNotes);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<SchoolPaymentDto?> RecordSchoolPaymentAsync(
        Guid schoolId,
        decimal amount,
        string paymentMode,
        string paymentStatus,
        DateOnly paidOn,
        string? periodLabel,
        string? referenceNumber,
        string? notes,
        Guid? recordedByUserId,
        DateOnly? nextDueDate = null,
        CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Record school payment via system scope");

        var school = await _db.Schools.FirstOrDefaultAsync(s => s.Id == schoolId, cancellationToken);
        if (school is null) return null;

        var payment = SchoolPayment.Create(
            schoolId,
            amount,
            paymentMode,
            paymentStatus,
            paidOn,
            periodLabel,
            referenceNumber,
            notes,
            recordedByUserId);

        _db.SchoolPayments.Add(payment);
        school.UpdateBilling(
            paymentMode,
            paymentStatus,
            school.SubscriptionPlan,
            school.BillingCycle,
            amount > 0 ? amount : school.SubscriptionAmount,
            paidOn,
            nextDueDate ?? school.NextDueDate,
            referenceNumber ?? school.PaymentReference,
            notes ?? school.BillingNotes);

        await _db.SaveChangesAsync(cancellationToken);

        return new SchoolPaymentDto(
            payment.Id,
            payment.SchoolId,
            payment.Amount,
            payment.PaymentMode,
            payment.PaymentStatus,
            payment.PaidOn,
            payment.PeriodLabel,
            payment.ReferenceNumber,
            payment.Notes,
            payment.RecordedByUserId,
            payment.CreatedAt);
    }

    public async Task<List<SchoolPaymentDto>> GetSchoolPaymentsAsync(Guid schoolId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Get school payments via system scope");

        return await _db.SchoolPayments
            .AsNoTracking()
            .Where(p => p.SchoolId == schoolId)
            .OrderByDescending(p => p.PaidOn)
            .ThenByDescending(p => p.CreatedAt)
            .Select(p => new SchoolPaymentDto(
                p.Id,
                p.SchoolId,
                p.Amount,
                p.PaymentMode,
                p.PaymentStatus,
                p.PaidOn,
                p.PeriodLabel,
                p.ReferenceNumber,
                p.Notes,
                p.RecordedByUserId,
                p.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}

public class SchoolSettingsService : ISchoolSettingsService
{
    private readonly ITenancyDbContext _db;
    private readonly ISystemScope _systemScope;

    public SchoolSettingsService(ITenancyDbContext db, ISystemScope systemScope)
    {
        _db = db;
        _systemScope = systemScope;
    }

    public async Task<SchoolSettingsDto?> GetSettingsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Get school settings by tenant ID");

        var settings = await _db.SchoolSettings
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        if (settings is null)
        {
            return new SchoolSettingsDto(
                tenantId,
                "Daily",
                new TimeSpan(11, 0, 0),
                "Percentage",
                ["en", "hi"]);
        }

        return new SchoolSettingsDto(
            settings.TenantId,
            settings.AttendanceMode,
            settings.CutOffTime,
            settings.GradingScheme,
            settings.SupportedLanguages);
    }

    public async Task<StaffAttendanceSettingsDto> GetStaffAttendanceSettingsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Get staff attendance settings by tenant ID");

        var settings = await _db.SchoolSettings
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        if (settings is null)
        {
            return new StaffAttendanceSettingsDto(
                tenantId,
                null,
                null,
                150,
                false,
                new TimeSpan(8, 30, 0),
                15,
                new TimeSpan(11, 0, 0),
                3,
                "CalendarDays",
                [DayOfWeek.Sunday]);
        }

        return new StaffAttendanceSettingsDto(
            settings.TenantId,
            settings.CampusLatitude,
            settings.CampusLongitude,
            settings.GeofenceRadiusMeters,
            settings.RequireStaffCheckOut,
            settings.StaffCheckInTime,
            settings.GracePeriodMinutes,
            settings.HalfDayCutOffTime,
            settings.LatesPerHalfDayDeduction,
            settings.PayrollDayBasis,
            settings.WeeklyOffDays);
    }
}
