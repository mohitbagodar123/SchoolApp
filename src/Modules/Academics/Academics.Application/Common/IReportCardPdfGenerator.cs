using School.Academics.Contracts.DTOs;

namespace School.Academics.Application.Common;

public interface IReportCardPdfGenerator
{
    byte[] GeneratePdf(ReportCardDetailDto model, string language = "en");
    byte[] GenerateBulkPdf(List<ReportCardDetailDto> models, string language = "en");
}
