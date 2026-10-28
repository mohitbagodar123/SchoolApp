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
            // Enforce masking requirement: must not be a 12-digit unmasked number
            var digitsOnly = new string(govtIdMasked.Where(char.IsDigit).ToArray());
            if (digitsOnly.Length == 12 && !govtIdMasked.Contains('X', StringComparison.OrdinalIgnoreCase))
            {
                // Mask all but last 4 digits automatically
                GovtIdMasked = $"XXXX-XXXX-{digitsOnly[^4..]}";
            }
            else
            {
                GovtIdMasked = govtIdMasked.Trim();
            }
        }
        else
        {
            GovtIdMasked = null;
        }

        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
