using School.Fees.Contracts.DTOs;

namespace School.Fees.Application.Common;

public interface IFeeReceiptPdfGenerator
{
    byte[] GenerateReceiptPdf(FeeInvoiceDto invoice, FeePaymentDto payment, string schoolName, string language = "en");
}
