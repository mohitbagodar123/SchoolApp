using School.Academics.Contracts.DTOs;

namespace School.Academics.Application.Common;

public interface IAdmitCardPdfGenerator
{
    byte[] GenerateAdmitCardPdf(List<StudentAdmitCardDto> admitCards, string language = "en");
    byte[] GenerateStudentIdCardPdf(List<StudentIdCardDto> idCards);
}
