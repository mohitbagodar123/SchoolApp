using School.Attendance.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Attendance.Domain.Entities;

public class StaffAttendanceOverrideRequest : TenantEntity
{
    protected StaffAttendanceOverrideRequest() { }

    public Guid StaffId { get; private set; }
    public DateOnly Date { get; private set; }
    public StaffOverrideRequestType RequestType { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public double? CapturedLat { get; private set; }
    public double? CapturedLng { get; private set; }
    public double? DistanceMeters { get; private set; }
    public EditRequestStatus Status { get; private set; } = EditRequestStatus.Pending;
    public Guid? DecidedByUserId { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }
    public string? DecisionNotes { get; private set; }

    public static StaffAttendanceOverrideRequest Create(
        Guid tenantId,
        Guid staffId,
        DateOnly date,
        StaffOverrideRequestType requestType,
        string reason,
        double? capturedLat,
        double? capturedLng,
        double? distanceMeters,
        Guid createdBy)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        var now = DateTimeOffset.UtcNow;
        return new StaffAttendanceOverrideRequest
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            StaffId = staffId,
            Date = date,
            RequestType = requestType,
            Reason = reason.Trim(),
            CapturedLat = capturedLat,
            CapturedLng = capturedLng,
            DistanceMeters = distanceMeters,
            Status = EditRequestStatus.Pending,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = createdBy
        };
    }

    public void Approve(Guid decidedByUserId, string? notes = null)
    {
        if (Status != EditRequestStatus.Pending)
        {
            throw new InvalidOperationException("Only pending override requests can be approved.");
        }

        Status = EditRequestStatus.Approved;
        DecidedByUserId = decidedByUserId;
        DecidedAt = DateTimeOffset.UtcNow;
        DecisionNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Reject(Guid decidedByUserId, string? notes = null)
    {
        if (Status != EditRequestStatus.Pending)
        {
            throw new InvalidOperationException("Only pending override requests can be rejected.");
        }

        Status = EditRequestStatus.Rejected;
        DecidedByUserId = decidedByUserId;
        DecidedAt = DateTimeOffset.UtcNow;
        DecisionNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
