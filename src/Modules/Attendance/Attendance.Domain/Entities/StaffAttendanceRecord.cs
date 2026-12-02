using School.Attendance.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Attendance.Domain.Entities;

public class StaffAttendanceRecord : TenantEntity
{
    protected StaffAttendanceRecord() { }

    public Guid StaffId { get; private set; }
    public DateOnly Date { get; private set; }
    public StaffAttendanceStatus Status { get; private set; } = StaffAttendanceStatus.Present;
    public StaffVerificationStatus VerificationStatus { get; private set; } = StaffVerificationStatus.Verified;

    public DateTimeOffset? CheckInAt { get; private set; }
    public double? CheckInLat { get; private set; }
    public double? CheckInLng { get; private set; }
    public double? CheckInAccuracyMeters { get; private set; }
    public double? CheckInDistanceMeters { get; private set; }
    public bool IsCheckInOffline { get; private set; }
    public bool IsMockLocationDetected { get; private set; }

    public DateTimeOffset? CheckOutAt { get; private set; }
    public double? CheckOutLat { get; private set; }
    public double? CheckOutLng { get; private set; }
    public double? CheckOutDistanceMeters { get; private set; }

    public string? OverrideReason { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public Guid? OpId { get; private set; }

    public static StaffAttendanceRecord CreateCheckIn(
        Guid tenantId,
        Guid staffId,
        DateOnly date,
        StaffAttendanceStatus status,
        StaffVerificationStatus verificationStatus,
        DateTimeOffset checkInAt,
        double? lat,
        double? lng,
        double? accuracyMeters,
        double? distanceMeters,
        bool isOffline,
        bool isMockLocation,
        Guid? opId = null,
        Guid? createdBy = null)
    {
        var now = DateTimeOffset.UtcNow;
        return new StaffAttendanceRecord
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            StaffId = staffId,
            Date = date,
            Status = status,
            VerificationStatus = verificationStatus,
            CheckInAt = checkInAt,
            CheckInLat = lat,
            CheckInLng = lng,
            CheckInAccuracyMeters = accuracyMeters,
            CheckInDistanceMeters = distanceMeters,
            IsCheckInOffline = isOffline,
            IsMockLocationDetected = isMockLocation,
            OpId = opId,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = createdBy
        };
    }

    public static StaffAttendanceRecord CreateManualOrLeave(
        Guid tenantId,
        Guid staffId,
        DateOnly date,
        StaffAttendanceStatus status,
        string reason,
        Guid markedByUserId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        var now = DateTimeOffset.UtcNow;
        return new StaffAttendanceRecord
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            StaffId = staffId,
            Date = date,
            Status = status,
            VerificationStatus = StaffVerificationStatus.Approved,
            OverrideReason = reason.Trim(),
            ApprovedByUserId = markedByUserId,
            ApprovedAt = now,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = markedByUserId
        };
    }

    public void RecordCheckOut(DateTimeOffset checkOutAt, double? lat, double? lng, double? distanceMeters)
    {
        CheckOutAt = checkOutAt;
        CheckOutLat = lat;
        CheckOutLng = lng;
        CheckOutDistanceMeters = distanceMeters;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Approve(StaffAttendanceStatus finalStatus, Guid approvedByUserId, string? notes)
    {
        Status = finalStatus;
        VerificationStatus = StaffVerificationStatus.Approved;
        ApprovedByUserId = approvedByUserId;
        ApprovedAt = DateTimeOffset.UtcNow;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            OverrideReason = notes.Trim();
        }
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Reject(Guid rejectedByUserId, string? notes)
    {
        Status = StaffAttendanceStatus.Absent;
        VerificationStatus = StaffVerificationStatus.Rejected;
        ApprovedByUserId = rejectedByUserId;
        ApprovedAt = DateTimeOffset.UtcNow;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            OverrideReason = notes.Trim();
        }
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateStatusManually(StaffAttendanceStatus status, string reason, Guid modifiedByUserId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        Status = status;
        VerificationStatus = StaffVerificationStatus.Approved;
        OverrideReason = reason.Trim();
        ApprovedByUserId = modifiedByUserId;
        ApprovedAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
