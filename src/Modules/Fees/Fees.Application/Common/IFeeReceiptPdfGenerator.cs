using School.Fees.Contracts.DTOs;
using School.SharedKernel.Primitives;

namespace School.Fees.Application.Common;

public record FeeReceiptSchoolInfo(
    string Name,
    string? Code = null,
    string? Board = null,
    string? ContactEmail = null,
    string? ContactMobile = null);

public interface IFeeReceiptPdfGenerator
{
    byte[] GenerateReceiptPdf(
        FeeInvoiceDto invoice,
        FeePaymentDto payment,
        string schoolName,
        string language = "en",
        FeeReceiptSchoolInfo? schoolInfo = null,
        PdfSignatureAssets? signatures = null);
}
