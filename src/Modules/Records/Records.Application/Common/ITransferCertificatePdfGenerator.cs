using School.SharedKernel.Primitives;

namespace School.Records.Application.Common;

public interface ITransferCertificatePdfGenerator
{
    byte[] GenerateTransferCertificatePdf(
        string schoolName,
        string studentName,
        string admissionNumber,
        DateOnly dateOfBirth,
        string lastClassName,
        string statusReason,
        DateOnly issueDate,
        string language = "en",
        PdfSignatureAssets? signatures = null,
        string? certificateNumber = null);

    byte[] GenerateBonafideCertificatePdf(
        string schoolName,
        string studentName,
        string guardianName,
        string admissionNumber,
        DateOnly dateOfBirth,
        string className,
        string academicYear,
        string purpose,
        DateOnly issueDate,
        string language = "en",
        PdfSignatureAssets? signatures = null,
        string? certificateNumber = null);
}
