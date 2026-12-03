using FluentValidation;
using Microsoft.EntityFrameworkCore;
using School.Attendance.Application.Common;
using School.Attendance.Contracts.DTOs;
using School.Attendance.Domain.Entities;
using School.Identity.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Attendance.Application.Commands;

public record CreateSchoolEventCommand(
    string Title,
    string? Description,
    DateOnly StartDate,
    DateOnly EndDate,
    string Category = "Academic",
    string Audience = "All") : ICommand<SchoolEventDto>;

public class CreateSchoolEventCommandValidator : AbstractValidator<CreateSchoolEventCommand>
{
    public CreateSchoolEventCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Audience).NotEmpty().MaximumLength(40);
    }
}

public class CreateSchoolEventCommandHandler : ICommandHandler<CreateSchoolEventCommand, SchoolEventDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;

    public CreateSchoolEventCommandHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<Result<SchoolEventDto>> HandleAsync(CreateSchoolEventCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!_tenantContext.TenantId.HasValue || _tenantContext.TenantId.Value == Guid.Empty)
        {
            return Result<SchoolEventDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        if (!Enum.TryParse<SchoolEventCategory>(command.Category, true, out var category) || !Enum.IsDefined(category))
        {
            category = SchoolEventCategory.Other;
        }

        var ev = SchoolEvent.Create(
            _tenantContext.TenantId.Value,
            command.Title,
            command.Description,
            command.StartDate,
            command.EndDate,
            category,
            command.Audience,
            _currentUser.UserId);

        await _db.SchoolEvents.AddAsync(ev, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<SchoolEventDto>.Success(new SchoolEventDto(
            ev.Id,
            ev.Title,
            ev.Description,
            ev.StartDate,
            ev.EndDate,
            ev.Category.ToString(),
            ev.Audience));
    }
}

public record DeleteSchoolEventCommand(Guid EventId) : ICommand<bool>;

public class DeleteSchoolEventCommandHandler : ICommandHandler<DeleteSchoolEventCommand, bool>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;

    public DeleteSchoolEventCommandHandler(IAttendanceDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<bool>> HandleAsync(DeleteSchoolEventCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!_tenantContext.TenantId.HasValue || _tenantContext.TenantId.Value == Guid.Empty)
        {
            return Result<bool>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var ev = await _db.SchoolEvents
            .FirstOrDefaultAsync(e => e.Id == command.EventId && e.TenantId == _tenantContext.TenantId.Value, cancellationToken);

        if (ev is null)
        {
            return Result<bool>.Failure(Error.NotFound("EVENT_NOT_FOUND", "School event not found."));
        }

        _db.SchoolEvents.Remove(ev);
        await _db.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}

public record GetSchoolCalendarQuery(int Year, int? Month = null) : IQuery<List<SchoolCalendarItemDto>>;

public class GetSchoolCalendarQueryHandler : IQueryHandler<GetSchoolCalendarQuery, List<SchoolCalendarItemDto>>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetSchoolCalendarQueryHandler(IAttendanceDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<SchoolCalendarItemDto>>> HandleAsync(GetSchoolCalendarQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!_tenantContext.TenantId.HasValue || _tenantContext.TenantId.Value == Guid.Empty)
        {
            return Result<List<SchoolCalendarItemDto>>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var start = query.Month.HasValue
            ? new DateOnly(query.Year, Math.Clamp(query.Month.Value, 1, 12), 1)
            : new DateOnly(query.Year, 1, 1);
        var end = query.Month.HasValue
            ? start.AddMonths(1).AddDays(-1)
            : new DateOnly(query.Year, 12, 31);

        var holidays = await _db.SchoolHolidays
            .AsNoTracking()
            .Where(h => h.TenantId == tenantId && h.Date >= start && h.Date <= end)
            .Select(h => new SchoolCalendarItemDto(
                h.Id,
                "Holiday",
                h.Name,
                null,
                h.Date,
                h.Date,
                "Holiday",
                "All",
                h.IsPaidHoliday))
            .ToListAsync(cancellationToken);

        var events = await _db.SchoolEvents
            .AsNoTracking()
            .Where(e => e.TenantId == tenantId && e.EndDate >= start && e.StartDate <= end)
            .Select(e => new SchoolCalendarItemDto(
                e.Id,
                "Event",
                e.Title,
                e.Description,
                e.StartDate,
                e.EndDate,
                e.Category.ToString(),
                e.Audience,
                false))
            .ToListAsync(cancellationToken);

        var combined = holidays
            .Concat(events)
            .OrderBy(i => i.StartDate)
            .ThenBy(i => i.ItemType)
            .ThenBy(i => i.Title)
            .ToList();

        return Result<List<SchoolCalendarItemDto>>.Success(combined);
    }
}
