using School.SharedKernel.Primitives;

namespace School.Records.Domain.Entities;

public class ConsentRecord : TenantEntity
{
    public Guid StudentId { get; set; }
    public Guid GuardianId { get; set; }
    public string Purpose { get; set; } = "ServiceDelivery"; // ServiceDelivery, Notifications, PhotoUse
    public string NoticeVersion { get; set; } = "v1.0";
    public bool IsGranted { get; set; } = true;
    public DateTimeOffset RecordedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? WithdrawnAt { get; set; }
    public string? EvidenceHash { get; set; }

    public Student? Student { get; set; }
    public Guardian? Guardian { get; set; }

    public void Withdraw()
    {
        IsGranted = false;
        WithdrawnAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
