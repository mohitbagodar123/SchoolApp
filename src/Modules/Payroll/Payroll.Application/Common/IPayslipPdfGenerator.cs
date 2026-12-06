using School.Payroll.Contracts.DTOs;
using School.SharedKernel.Primitives;

namespace School.Payroll.Application.Common;

public interface IPayslipPdfGenerator
{
    byte[] GeneratePayslipPdf(
        PayrollLineItemDto item,
        int year,
        int month,
        string schoolName,
        string language = "en",
        PdfSignatureAssets? signatures = null);
}
