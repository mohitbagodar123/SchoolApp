using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using School.Records.Application.Common;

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
        string language = "en")
    {
        var isHindi = string.Equals(language, "hi", StringComparison.OrdinalIgnoreCase);
        var fontFamily = isHindi ? "Noto Sans Devanagari" : "Noto Sans";
        var fallbackFamily = isHindi ? "Noto Sans" : "Noto Sans Devanagari";
        var title = isHindi ? "स्थानांतरण प्रमाण पत्र (TRANSFER CERTIFICATE)" : "TRANSFER & BONAFIDE CERTIFICATE";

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
                    col.Item().Text($"{(isHindi ? "प्रवेश संख्या (Admission No.)" : "Admission Number")}: {admissionNumber}").SemiBold();
                    col.Item().Text($"{(isHindi ? "विद्यार्थी का नाम (Student Name)" : "Student Name")}: {studentName}").Bold().FontSize(13);
                    col.Item().Text($"{(isHindi ? "जन्म तिथि (Date of Birth)" : "Date of Birth")}: {dateOfBirth:dd-MMM-yyyy}");
                    col.Item().Text($"{(isHindi ? "अंतिम कक्षा (Last Class Attended)" : "Last Class Attended")}: {lastClassName}");
                    col.Item().Text($"{(isHindi ? "कारण (Reason)" : "Reason for Leaving / Status")}: {statusReason}");
                    col.Item().Text($"{(isHindi ? "जारी करने की तिथि (Issue Date)" : "Date of Issue")}: {issueDate:dd-MMM-yyyy}");
                    col.Item().PaddingTop(24).Row(row =>
                    {
                        row.RelativeItem().Text(isHindi ? "कक्षा अध्यापक के हस्ताक्षर" : "Class Teacher Signature");
                        row.RelativeItem().AlignRight().Text(isHindi ? "प्रधानाचार्य के हस्ताक्षर एवं मुहर" : "Principal Signature & Seal").Bold();
                    });
                });

                page.Footer().AlignCenter().Text("Issued via Vidyalaya School Management Platform").FontSize(8).FontColor(Colors.Grey.Darken1);
            });
        });

        return document.GeneratePdf();
    }
}
