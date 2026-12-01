using School.SharedKernel.Primitives;

namespace School.Records.Domain.Entities;

public class StudentSensitiveInfo : TenantEntity
{
    public Guid StudentId { get; set; }
    public string? MedicalNotesEncrypted { get; set; }
    public string? DisabilityEncrypted { get; set; }
    public string? GovtIdMasked { get; set; } // e.g. "XXXX-XXXX-1234" - NEVER store full Aadhaar per STU-004!
    public int KeyVersion { get; set; } = 1;

    public Student? Student { get; set; }

    public void Update(string? medicalNotesEncrypted, string? disabilityEncrypted, string? govtIdMasked)
    {
        MedicalNotesEncrypted = medicalNotesEncrypted;
        DisabilityEncrypted = disabilityEncrypted;

        if (!string.IsNullOrWhiteSpace(govtIdMasked))
        {
            var trimmed = govtIdMasked.Trim();
            var digitsOnly = new string(trimmed.Where(char.IsDigit).ToArray());
            if (digitsOnly.Length >= 12)
            {
                // Always mask all but the last 4 digits for Aadhaar/12+ digit Govt IDs
                GovtIdMasked = $"XXXX-XXXX-{digitsOnly[^4..]}";
            }
            else if (trimmed.Length > 4)
            {
                GovtIdMasked = string.Concat(new string('X', trimmed.Length - 4), trimmed.AsSpan(trimmed.Length - 4));
            }
            else
            {
                GovtIdMasked = trimmed;
            }
        }
        else
        {
            GovtIdMasked = null;
        }

        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
