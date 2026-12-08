using School.SharedKernel.Primitives;

namespace School.Records.Domain.Entities;

public enum CertificateType
{
    Bonafide = 1,
    Transfer = 2
}

public class CertificateIssuance : TenantEntity
{
    protected CertificateIssuance() { }

    public Guid StudentId { get; private set; }
    public Guid OperationId { get; private set; }
    public string StudentName { get; private set; } = string.Empty;
    public string AdmissionNumber { get; private set; } = string.Empty;
    public CertificateType Type { get; private set; }
    public string CertificateNumber { get; private set; } = string.Empty;
    public string ClassName { get; private set; } = string.Empty;
    public string Details { get; private set; } = string.Empty;
    public string? AcademicYear { get; private set; }
    public string Language { get; private set; } = "en";
    public DateTimeOffset IssuedAt { get; private set; }
    public Guid IssuedByUserId { get; private set; }
    public byte[] PdfBytes { get; private set; } = [];

    public static CertificateIssuance Create(
        Guid id,
        Guid operationId,
        string certificateNumber,
        Guid tenantId,
        Guid studentId,
        string studentName,
        string admissionNumber,
        CertificateType type,
        string className,
        string details,
        string? academicYear,
        string language,
        Guid issuedByUserId,
        byte[] pdfBytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(studentName);
        ArgumentException.ThrowIfNullOrWhiteSpace(admissionNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(className);
        ArgumentException.ThrowIfNullOrWhiteSpace(details);
        ArgumentNullException.ThrowIfNull(pdfBytes);
        if (pdfBytes.Length == 0) throw new ArgumentException("Certificate PDF cannot be empty.", nameof(pdfBytes));

        var now = DateTimeOffset.UtcNow;

        return new CertificateIssuance
        {
            Id = id,
            TenantId = tenantId,
            StudentId = studentId,
            OperationId = operationId,
            StudentName = studentName.Trim(),
            AdmissionNumber = admissionNumber.Trim(),
            Type = type,
            CertificateNumber = certificateNumber,
            ClassName = className.Trim(),
            Details = details.Trim(),
            AcademicYear = string.IsNullOrWhiteSpace(academicYear) ? null : academicYear.Trim(),
            Language = string.Equals(language, "hi", StringComparison.OrdinalIgnoreCase) ? "hi" : "en",
            IssuedAt = now,
            IssuedByUserId = issuedByUserId,
            PdfBytes = pdfBytes,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = issuedByUserId
        };
    }

    public static string CreateCertificateNumber(Guid id, CertificateType type)
    {
        var prefix = type == CertificateType.Transfer ? "TC" : "BON";
        return $"{prefix}-{DateTimeOffset.UtcNow.Year}-{id.ToString("N")[..8].ToUpperInvariant()}";
    }
}
