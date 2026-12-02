using School.Payroll.Contracts.DTOs;

namespace School.Payroll.Application.Common;

public interface IPayslipPdfGenerator
{
    byte[] GeneratePayslipPdf(
        PayrollLineItemDto item,
        int year,
        int month,
        string schoolName,
        string language = "en");
}
