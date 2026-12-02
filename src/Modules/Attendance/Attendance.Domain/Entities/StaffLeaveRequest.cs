using School.Attendance.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Attendance.Domain.Entities;

public class StaffLeaveRequest : TenantEntity
{
    protected StaffLeaveRequest() { }

    public Guid StaffId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public StaffLeaveType LeaveType { get; private set; }
    public bool IsHalfDay { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public LeaveStatus Status { get; private set; } = LeaveStatus.Pending;
    public Guid RequestedByUserId { get; private set; }
    public Guid? DecidedByUserId { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }
    public string? DecisionNotes { get; private set; }

    public static StaffLeaveRequest Create(
        Guid tenantId,
        Guid staffId,
        DateOnly startDate,
        DateOnly endDate,
        StaffLeaveType leaveType,
        bool isHalfDay,
        string reason,
        Guid requestedByUserId)
    {
        if (endDate < startDate)
        {
            throw new ArgumentException("End date must be on or after start date.", nameof(endDate));
        }

        if (isHalfDay && endDate != startDate)
        {
            throw new ArgumentException("Half-day leave must be for a single date.", nameof(isHalfDay));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        var now = DateTimeOffset.UtcNow;
        return new StaffLeaveRequest
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            StaffId = staffId,
            StartDate = startDate,
            EndDate = endDate,
            LeaveType = leaveType,
            IsHalfDay = isHalfDay,
            Reason = reason.Trim(),
            Status = LeaveStatus.Pending,
            RequestedByUserId = requestedByUserId,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = requestedByUserId
        };
    }

    public decimal CalculateRequestedDays()
    {
        if (IsHalfDay)
        {
            return 0.5m;
        }

        return EndDate.DayNumber - StartDate.DayNumber + 1;
    }

    public void Approve(Guid decidedByUserId, string? notes = null)
    {
        if (Status != LeaveStatus.Pending)
        {
            throw new InvalidOperationException("Only pending staff leave requests can be approved.");
        }

        Status = LeaveStatus.Approved;
        DecidedByUserId = decidedByUserId;
        DecidedAt = DateTimeOffset.UtcNow;
        DecisionNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Reject(Guid decidedByUserId, string? notes = null)
    {
        if (Status != LeaveStatus.Pending)
        {
            throw new InvalidOperationException("Only pending staff leave requests can be rejected.");
        }

        Status = LeaveStatus.Rejected;
        DecidedByUserId = decidedByUserId;
        DecidedAt = DateTimeOffset.UtcNow;
        DecisionNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Cancel()
    {
        if (Status != LeaveStatus.Pending)
        {
            throw new InvalidOperationException("Only pending staff leave requests can be cancelled.");
        }

        Status = LeaveStatus.Cancelled;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}

public class StaffLeaveBalance : TenantEntity
{
    protected StaffLeaveBalance() { }

    public Guid StaffId { get; private set; }
    public int Year { get; private set; }
    public StaffLeaveType LeaveType { get; private set; }
    public decimal AllocatedDays { get; private set; }
    public decimal UsedDays { get; private set; }

    public decimal RemainingDays => Math.Max(0, AllocatedDays - UsedDays);

    public static StaffLeaveBalance Create(
        Guid tenantId,
        Guid staffId,
        int year,
        StaffLeaveType leaveType,
        decimal allocatedDays)
    {
        var now = DateTimeOffset.UtcNow;
        return new StaffLeaveBalance
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            StaffId = staffId,
            Year = year,
            LeaveType = leaveType,
            AllocatedDays = allocatedDays,
            UsedDays = 0,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void Consume(decimal days)
    {
        if (days <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(days), "Days must be positive.");
        }

        UsedDays += days;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}

public class SchoolHoliday : TenantEntity
{
    protected SchoolHoliday() { }

    public DateOnly Date { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public bool IsPaidHoliday { get; private set; } = true;

    public static SchoolHoliday Create(Guid tenantId, DateOnly date, string name, bool isPaidHoliday = true, Guid? createdBy = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var now = DateTimeOffset.UtcNow;
        return new SchoolHoliday
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            Date = date,
            Name = name.Trim(),
            IsPaidHoliday = isPaidHoliday,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = createdBy
        };
    }
}
