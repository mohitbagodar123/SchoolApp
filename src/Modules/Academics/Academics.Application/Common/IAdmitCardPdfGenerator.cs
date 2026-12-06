using School.Academics.Contracts.DTOs;
using School.SharedKernel.Primitives;

namespace School.Academics.Application.Common;

public interface IAdmitCardPdfGenerator
{
    byte[] GenerateAdmitCardPdf(List<StudentAdmitCardDto> admitCards, string language = "en", PdfSignatureAssets? signatures = null);
    byte[] GenerateStudentIdCardPdf(List<StudentIdCardDto> idCards, PdfSignatureAssets? signatures = null);
}
