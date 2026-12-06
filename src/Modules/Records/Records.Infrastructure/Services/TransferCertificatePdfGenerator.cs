using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using School.Records.Application.Common;
using School.SharedKernel.Primitives;

namespace School.Records.Infrastructure.Services;

public class TransferCertificatePdfGenerator : ITransferCertificatePdfGenerator
{
    static TransferCertificatePdfGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GenerateTransferCertificatePdf(
        string schoolName,
        string studentName,
        string admissionNumber,
        DateOnly dateOfBirth,
        string lastClassName,
        string statusReason,
        DateOnly issueDate,
        string language = "en",
        PdfSignatureAssets? signatures = null,
        string? certificateNumber = null)
    {
        var isHindi = string.Equals(language, "hi", StringComparison.OrdinalIgnoreCase);
        var title = isHindi ? "स्थानांतरण प्रमाण पत्र (TRANSFER CERTIFICATE)" : "TRANSFER CERTIFICATE";

        return BuildCertificatePdf(schoolName, title, issueDate, isHindi, signatures, col =>
        {
            col.Item().Text($"{(isHindi ? "प्रवेश संख्या (Admission No.)" : "Admission Number")}: {admissionNumber}").SemiBold();
            col.Item().Text($"{(isHindi ? "विद्यार्थी का नाम (Student Name)" : "Student Name")}: {studentName}").Bold().FontSize(13);
            col.Item().Text($"{(isHindi ? "जन्म तिथि (Date of Birth)" : "Date of Birth")}: {dateOfBirth:dd-MMM-yyyy}");
            col.Item().Text($"{(isHindi ? "अंतिम कक्षा (Last Class Attended)" : "Last Class Attended")}: {lastClassName}");
            col.Item().Text($"{(isHindi ? "कारण (Reason)" : "Reason for Leaving / Status")}: {statusReason}");
            col.Item().Text($"{(isHindi ? "जारी करने की तिथि (Issue Date)" : "Date of Issue")}: {issueDate:dd-MMM-yyyy}");
        }, certificateNumber);
    }

    public byte[] GenerateBonafideCertificatePdf(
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
        string? certificateNumber = null)
    {
        var isHindi = string.Equals(language, "hi", StringComparison.OrdinalIgnoreCase);
        var title = isHindi ? "अध्ययन / वास्तविक छात्र प्रमाण पत्र (BONAFIDE CERTIFICATE)" : "BONAFIDE & STUDY CERTIFICATE";

        return BuildCertificatePdf(schoolName, title, issueDate, isHindi, signatures, col =>
        {
            var bodyText = isHindi
                ? $"प्रमाणित किया जाता है कि {studentName} (पुत्र/पुत्री {guardianName}), प्रवेश संख्या {admissionNumber}, जन्म तिथि {dateOfBirth:dd-MMM-yyyy}, इस विद्यालय के शैक्षणिक सत्र {academicYear} में कक्षा {className} के नियमित छात्र/छात्रा हैं।"
                : $"This is to certify that {studentName}, S/o / D/o {guardianName}, bearing Admission No. {admissionNumber} and Date of Birth {dateOfBirth:dd-MMM-yyyy}, is a bonafide regular student of {className} at {schoolName} for the academic session {academicYear}.";

            col.Item().Text(bodyText).LineHeight(1.5f);
            col.Item().PaddingTop(6).Text($"{(isHindi ? "प्रयोजन (Purpose)" : "Purpose")}: {purpose}").SemiBold();
            col.Item().Text($"{(isHindi ? "जारी करने की तिथि (Issue Date)" : "Date of Issue")}: {issueDate:dd-MMM-yyyy}");
        }, certificateNumber);
    }

    private static byte[] BuildCertificatePdf(
        string schoolName,
        string title,
        DateOnly issueDate,
        bool isHindi,
        PdfSignatureAssets? signatures,
        Action<ColumnDescriptor> renderBody,
        string? certificateNumber = null)
    {
        var fontFamily = isHindi ? "Noto Sans Devanagari" : "Noto Sans";
        var fallbackFamily = isHindi ? "Noto Sans" : "Noto Sans Devanagari";

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2.5f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(11).FontFamily(fontFamily, fallbackFamily, "Arial"));

                page.Header().Column(col =>
                {
                    col.Item().AlignCenter().Text(schoolName).FontSize(18).Bold().FontColor(Colors.Blue.Darken3);
                    col.Item().AlignCenter().Text(title).FontSize(13).SemiBold().FontColor(Colors.Grey.Darken3);
                    col.Item().PaddingVertical(8).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                });

                page.Content().PaddingVertical(16).Column(col =>
                {
                    col.Spacing(10);
                    renderBody(col);
                    if (!string.IsNullOrWhiteSpace(certificateNumber))
                    {
                        col.Item().Text($"Certificate No.: {certificateNumber}").SemiBold();
                    }
                    col.Item().PaddingTop(24).Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            if (signatures?.ClassTeacherSignature is { Length: > 0 })
                            {
                                c.Item().Height(26).Image(signatures.ClassTeacherSignature).FitArea();
                            }
                            else
                            {
                                c.Item().Height(26);
                            }
                            c.Item().Text(isHindi ? "कक्षा अध्यापक के हस्ताक्षर" : "Class Teacher Signature");
                            if (signatures?.ClassTeacherSignature is { Length: > 0 })
                            {
                                var cap = string.IsNullOrWhiteSpace(signatures.ClassTeacherName) ? "Digitally Signed" : $"Digitally Signed • {signatures.ClassTeacherName}";
                                c.Item().Text(cap).FontSize(7.5f).FontColor(Colors.Grey.Darken1);
                            }
                        });

                        row.RelativeItem().AlignRight().Row(pRow =>
                        {
                            pRow.RelativeItem().Column(c =>
                            {
                                if (signatures?.PrincipalSignature is { Length: > 0 })
                                {
                                    c.Item().Height(26).AlignRight().Image(signatures.PrincipalSignature).FitArea();
                                }
                                else
                                {
                                    c.Item().Height(26);
                                }
                                c.Item().AlignRight().Text(isHindi ? "प्रधानाचार्य के हस्ताक्षर एवं मुहर" : "Principal Signature & Seal").Bold();
                                if (signatures?.PrincipalSignature is { Length: > 0 })
                                {
                                    var cap = string.IsNullOrWhiteSpace(signatures.PrincipalName) ? "Digitally Signed" : $"Digitally Signed • {signatures.PrincipalName}";
                                    c.Item().AlignRight().Text(cap).FontSize(7.5f).FontColor(Colors.Grey.Darken1);
                                }
                            });
                            if (signatures?.SchoolSeal is { Length: > 0 })
                            {
                                pRow.ConstantItem(8);
                                pRow.ConstantItem(42).Height(42).AlignMiddle().Image(signatures.SchoolSeal).FitArea();
                            }
                        });
                    });
                });

                page.Footer().AlignCenter().Text($"Issued via Vidyalaya • {issueDate:dd-MMM-yyyy}").FontSize(8).FontColor(Colors.Grey.Darken1);
            });
        });

        return document.GeneratePdf();
    }
}
