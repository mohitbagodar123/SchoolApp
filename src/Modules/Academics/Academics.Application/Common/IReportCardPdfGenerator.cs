using School.Academics.Contracts.DTOs;
using School.SharedKernel.Primitives;

namespace School.Academics.Application.Common;

public interface IReportCardPdfGenerator
{
    byte[] GeneratePdf(ReportCardDetailDto model, string language = "en", PdfSignatureAssets? signatures = null);
    byte[] GenerateBulkPdf(List<ReportCardDetailDto> models, string language = "en", PdfSignatureAssets? signatures = null);
}
