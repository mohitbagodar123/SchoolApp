using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using School.Academics.Application.Common;
using School.Academics.Contracts.DTOs;
using School.SharedKernel.Primitives;

namespace School.Academics.Infrastructure.Services;

public class QuestPdfReportCardGenerator : IReportCardPdfGenerator
{
    static QuestPdfReportCardGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GeneratePdf(ReportCardDetailDto model, string language = "en", PdfSignatureAssets? signatures = null)
    {
        ArgumentNullException.ThrowIfNull(model);
        return GenerateBulkPdf([model], language, signatures);
    }

    public byte[] GenerateBulkPdf(List<ReportCardDetailDto> models, string language = "en", PdfSignatureAssets? signatures = null)
    {
        ArgumentNullException.ThrowIfNull(models);
        if (models.Count == 0)
        {
            return [];
        }

        bool isHindi = string.Equals(language, "hi", StringComparison.OrdinalIgnoreCase);

        var document = Document.Create(container =>
        {
            foreach (var model in models)
            {
                ComposeReportCardPage(container, model, isHindi, signatures);
            }
        });

        return document.GeneratePdf();
    }

    private static void ComposeReportCardPage(IDocumentContainer container, ReportCardDetailDto model, bool isHindi, PdfSignatureAssets? signatures)
    {

        // Multilingual labels for English and Hindi (Devanagari per ACA-007)
        string title = isHindi ? "प्रगति विवरण (रिपोर्ट कार्ड)" : "STUDENT REPORT CARD";
        string academicYearLabel = isHindi ? "सत्र" : "Academic Session";
        string studentNameLabel = isHindi ? "छात्र का नाम" : "Student Name";
        string admissionNoLabel = isHindi ? "प्रवेश संख्या" : "Admission No";
        string rollNoLabel = isHindi ? "अनुक्रमांक" : "Roll No";
        string classSectionLabel = isHindi ? "कक्षा एवं वर्ग" : "Class & Section";
        string subjectHeader = isHindi ? "विषय" : "Subject";
        string maxMarksHeader = isHindi ? "पूर्णांक" : "Max Marks";
        string passingMarksHeader = isHindi ? "उत्तीर्णांक" : "Passing Marks";
        string marksObtainedHeader = isHindi ? "प्राप्तांक" : "Marks Obtained";
        string gradeHeader = isHindi ? "ग्रेड" : "Grade";
        string remarksHeader = isHindi ? "टिप्पणी" : "Remarks";
        string totalLabel = isHindi ? "कुल प्राप्तांक" : "Total Marks";
        string percentageLabel = isHindi ? "प्रतिशत" : "Percentage";
        string overallGradeLabel = isHindi ? "समग्र ग्रेड" : "Overall Grade";
        string rankLabel = isHindi ? "कक्षा रैंक" : "Class Rank";
        string attendanceLabel = isHindi ? "उपस्थिति" : "Attendance";
        string teacherRemarksLabel = isHindi ? "शिक्षक टिप्पणी" : "Class Teacher's Remarks";
        string principalRemarksLabel = isHindi ? "प्रधानाचार्य टिप्पणी" : "Principal's Remarks";
        string signatureTeacher = isHindi ? "कक्षा शिक्षक के हस्ताक्षर" : "Class Teacher Signature";
        string signaturePrincipal = isHindi ? "प्रधानाचार्य के हस्ताक्षर" : "Principal Signature";

        container.Page(page =>
        {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.PageColor(Colors.White);
                var fontFamily = isHindi ? "Noto Sans Devanagari" : "Noto Sans";
                var fallbackFamily = isHindi ? "Noto Sans" : "Noto Sans Devanagari";
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily(fontFamily, fallbackFamily, "Arial"));

                // Header
                page.Header().Column(col =>
                {
                    col.Item().AlignCenter().Text(model.SchoolName).FontSize(16).Bold().FontColor(Colors.Blue.Darken3);
                    if (!string.IsNullOrWhiteSpace(model.SchoolBoard))
                    {
                        col.Item().AlignCenter().Text($"Affiliated to {model.SchoolBoard}").FontSize(9).FontColor(Colors.Grey.Medium);
                    }
                    var provisionalTag = model.IsProvisional
                        ? (isHindi ? " [अनंतिम]" : " [PROVISIONAL]")
                        : string.Empty;
                    col.Item().AlignCenter().Text($"{title} - {model.ExamName}{provisionalTag}").FontSize(12).SemiBold().FontColor(model.IsProvisional ? Colors.Orange.Darken3 : Colors.Grey.Darken3);
                    col.Item().AlignCenter().Text($"{academicYearLabel}: {model.AcademicYearName}").FontSize(9).Italic();
                    col.Item().PaddingVertical(5).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                });

                // Content
                page.Content().Column(col =>
                {
                    // Student Info Grid
                    col.Item().PaddingBottom(10).Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn(1);
                            cols.RelativeColumn(2);
                            cols.RelativeColumn(1);
                            cols.RelativeColumn(2);
                        });

                        table.Cell().Text(studentNameLabel).Bold();
                        table.Cell().Text(model.StudentName);
                        table.Cell().Text(admissionNoLabel).Bold();
                        table.Cell().Text(model.AdmissionNumber);

                        table.Cell().Text(rollNoLabel).Bold();
                        table.Cell().Text(model.RollNumber);
                        table.Cell().Text(classSectionLabel).Bold();
                        table.Cell().Text($"{model.ClassName} - {model.SectionName}");
                    });

                    // Subject Scores Table
                    col.Item().PaddingBottom(10).Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn(3); // Subject
                            cols.RelativeColumn(1.5f); // Max Marks
                            cols.RelativeColumn(1.5f); // Passing
                            cols.RelativeColumn(1.5f); // Obtained
                            cols.RelativeColumn(1); // Grade
                            cols.RelativeColumn(2); // Remarks
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text(subjectHeader).Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4).AlignCenter().Text(maxMarksHeader).Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4).AlignCenter().Text(passingMarksHeader).Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4).AlignCenter().Text(marksObtainedHeader).Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4).AlignCenter().Text(gradeHeader).Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4).PaddingLeft(4).Text(remarksHeader).Bold();
                        });

                        foreach (var sub in model.Subjects)
                        {
                            string marksText = sub.IsPending
                                ? "-"
                                : sub.IsAbsent ? "AB" : sub.IsExempt ? "EX" : sub.MarksObtained?.ToString("F1") ?? "-";
                            string subjectDisplay = sub.IsProvisional ? $"{sub.SubjectName} *" : sub.SubjectName;
                            string remarksDisplay = sub.IsPending
                                ? (isHindi ? "लंबित" : "Pending")
                                : (sub.Remarks ?? "-");

                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(subjectDisplay);
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignCenter().Text(sub.MaxMarks.ToString("F0"));
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignCenter().Text(sub.PassingMarks.ToString("F0"));
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignCenter().Text(marksText).Bold();
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignCenter().Text(sub.IsPending ? "-" : sub.GradeLabel);
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).PaddingLeft(4).Text(remarksDisplay).FontSize(8);
                        }
                    });

                    // Performance & Attendance Summary Box
                    col.Item().Background(Colors.Grey.Lighten4).Padding(8).Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn(1);
                            cols.RelativeColumn(1);
                            cols.RelativeColumn(1);
                            cols.RelativeColumn(1);
                        });

                        table.Cell().Text($"{totalLabel}:").Bold();
                        table.Cell().Text($"{model.TotalMarksObtained:F1} / {model.MaxPossibleMarks:F1}");

                        table.Cell().Text($"{percentageLabel}:").Bold();
                        table.Cell().Text($"{model.Percentage:F2}%").Bold();

                        table.Cell().Text($"{overallGradeLabel}:").Bold();
                        table.Cell().Text(model.OverallGrade).Bold().FontColor(Colors.Blue.Darken2);

                        table.Cell().Text($"{rankLabel}:").Bold();
                        table.Cell().Text(model.Rank.HasValue ? $"#{model.Rank.Value}" : "N/A");

                        table.Cell().ColumnSpan(2).Text($"{attendanceLabel}: {model.AttendanceDaysPresent} / {model.AttendanceDaysTotal} days ({model.AttendancePercentage:F1}%)");
                    });

                    // Remarks
                    col.Item().PaddingTop(10).Column(rem =>
                    {
                        if (!string.IsNullOrWhiteSpace(model.TeacherRemarks))
                        {
                            rem.Item().Text($"{teacherRemarksLabel}: {model.TeacherRemarks}").Italic();
                        }
                        if (!string.IsNullOrWhiteSpace(model.PrincipalRemarks))
                        {
                            rem.Item().Text($"{principalRemarksLabel}: {model.PrincipalRemarks}").Italic();
                        }
                    });

                    // Signatures
                    col.Item().PaddingTop(24).Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            if (signatures?.ClassTeacherSignature is { Length: > 0 })
                            {
                                c.Item().Height(26).AlignCenter().Image(signatures.ClassTeacherSignature).FitArea();
                            }
                            else
                            {
                                c.Item().Height(26);
                            }
                            c.Item().LineHorizontal(1).LineColor(Colors.Grey.Medium);
                            c.Item().PaddingTop(4).AlignCenter().Text(signatureTeacher).FontSize(9);
                            if (signatures?.ClassTeacherSignature is { Length: > 0 })
                            {
                                var caption = string.IsNullOrWhiteSpace(signatures.ClassTeacherName)
                                    ? "Digitally Signed"
                                    : $"Digitally Signed • {signatures.ClassTeacherName}";
                                c.Item().AlignCenter().Text(caption).FontSize(7).FontColor(Colors.Grey.Darken1);
                            }
                        });

                        row.ConstantItem(50);

                        row.RelativeItem().Row(pRow =>
                        {
                            pRow.RelativeItem().Column(c =>
                            {
                                if (signatures?.PrincipalSignature is { Length: > 0 })
                                {
                                    c.Item().Height(26).AlignCenter().Image(signatures.PrincipalSignature).FitArea();
                                }
                                else
                                {
                                    c.Item().Height(26);
                                }
                                c.Item().LineHorizontal(1).LineColor(Colors.Grey.Medium);
                                c.Item().PaddingTop(4).AlignCenter().Text(signaturePrincipal).FontSize(9);
                                if (signatures?.PrincipalSignature is { Length: > 0 })
                                {
                                    var caption = string.IsNullOrWhiteSpace(signatures.PrincipalName)
                                        ? "Digitally Signed"
                                        : $"Digitally Signed • {signatures.PrincipalName}";
                                    c.Item().AlignCenter().Text(caption).FontSize(7).FontColor(Colors.Grey.Darken1);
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

                // Footer
                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("Generated via Vidyalaya School Management Platform • Page ");
                    x.CurrentPageNumber();
                    x.Span(" of ");
                    x.TotalPages();
                });
        });
    }
}
