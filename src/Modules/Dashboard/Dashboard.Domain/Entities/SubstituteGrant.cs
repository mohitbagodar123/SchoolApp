using School.SharedKernel.Primitives;

namespace School.Dashboard.Domain.Entities;

public class SubstituteGrant : TenantEntity
{
    protected SubstituteGrant() { }

    public Guid SectionId { get; private set; }
    public Guid SubstituteTeacherUserId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;

    public static SubstituteGrant Create(
        Guid tenantId,
        Guid sectionId,
        Guid substituteTeacherUserId,
        DateOnly startDate,
        DateOnly endDate,
        string reason)
    {
        if (endDate < startDate)
        {
            throw new ArgumentException("End date cannot be earlier than start date.");
        }

        return new SubstituteGrant
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            SectionId = sectionId,
            SubstituteTeacherUserId = substituteTeacherUserId,
            StartDate = startDate,
            EndDate = endDate,
            Reason = reason.Trim(),
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public bool IsEligible(DateOnly onDate)
    {
        return IsActive && onDate >= StartDate && onDate <= EndDate;
    }

    public void Revoke()
    {
        IsActive = false;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
