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
        string language = "en");
}
