using School.SharedKernel.Primitives;

namespace School.Attendance.Domain.Entities;

public enum SchoolEventCategory
{
    Academic = 1,
    Exam = 2,
    PTM = 3,
    Sports = 4,
    Cultural = 5,
    Other = 6
}

public class SchoolEvent : TenantEntity
{
    protected SchoolEvent() { }

    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public SchoolEventCategory Category { get; private set; } = SchoolEventCategory.Academic;
    public string Audience { get; private set; } = "All";

    public static SchoolEvent Create(
        Guid tenantId,
        string title,
        string? description,
        DateOnly startDate,
        DateOnly endDate,
        SchoolEventCategory category = SchoolEventCategory.Academic,
        string audience = "All",
        Guid? createdBy = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        if (endDate < startDate)
        {
            throw new ArgumentException("End date cannot be earlier than start date.", nameof(endDate));
        }

        var now = DateTimeOffset.UtcNow;
        return new SchoolEvent
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            Title = title.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            StartDate = startDate,
            EndDate = endDate,
            Category = category,
            Audience = string.IsNullOrWhiteSpace(audience) ? "All" : audience.Trim(),
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = createdBy
        };
    }
}
