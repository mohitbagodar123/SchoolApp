using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using School.Academics.Application.Common;
using School.Academics.Contracts.DTOs;
using School.SharedKernel.Primitives;

namespace School.Academics.Infrastructure.Services;

public class QuestPdfAdmitCardGenerator : IAdmitCardPdfGenerator
{
    static QuestPdfAdmitCardGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GenerateAdmitCardPdf(List<StudentAdmitCardDto> admitCards, string language = "en", PdfSignatureAssets? signatures = null)
    {
        ArgumentNullException.ThrowIfNull(admitCards);

        bool isHindi = string.Equals(language, "hi", StringComparison.OrdinalIgnoreCase);

        var document = Document.Create(container =>
        {
            foreach (var card in admitCards)
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1.5f, Unit.Centimetre);
                    page.PageColor(Colors.White);

                    var fontFamily = isHindi ? "Noto Sans Devanagari" : "Noto Sans";
                    var fallbackFamily = isHindi ? "Noto Sans" : "Noto Sans Devanagari";
                    page.DefaultTextStyle(x => x.FontSize(9.5f).FontFamily(fontFamily, fallbackFamily, "Arial"));

                    page.Content().Border(1.5f).BorderColor(Colors.Blue.Darken3).Padding(16).Column(col =>
                    {
                        // 1. School Header
                        col.Item().AlignCenter().Text(card.SchoolName).FontSize(17).Bold().FontColor(Colors.Blue.Darken3);
                        col.Item().AlignCenter().Text($"{card.SchoolBoard} • School Code: {card.SchoolCode}").FontSize(10).FontColor(Colors.Grey.Darken2);
                        col.Item().PaddingTop(6).AlignCenter().Container()
                            .Background(Colors.Blue.Lighten4)
                            .PaddingVertical(4)
                            .PaddingHorizontal(16)
                            .Text($"ADMIT CARD / HALL TICKET • {card.ExamTitle.ToUpperInvariant()} ({card.AcademicSession})")
                            .FontSize(11)
                            .Bold()
                            .FontColor(Colors.Blue.Darken4);

                        col.Item().PaddingVertical(10).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);

                        // 2. Student Info & Photo Box
                        col.Item().Row(row =>
                        {
                            row.RelativeItem(3).Column(detailsCol =>
                            {
                                detailsCol.Item().Row(r =>
                                {
                                    r.ConstantItem(120).Text("Candidate Name:").Bold();
                                    r.RelativeItem().Text(card.StudentName).Bold().FontColor(Colors.Blue.Darken2);
                                });
                                detailsCol.Item().PaddingTop(4).Row(r =>
                                {
                                    r.ConstantItem(120).Text("Roll Number:").Bold();
                                    r.RelativeItem().Text(card.RollNumber).Bold();
                                });
                                detailsCol.Item().PaddingTop(4).Row(r =>
                                {
                                    r.ConstantItem(120).Text("Admission No:").Bold();
                                    r.RelativeItem().Text(card.AdmissionNumber);
                                });
                                detailsCol.Item().PaddingTop(4).Row(r =>
                                {
                                    r.ConstantItem(120).Text("Class & Section:").Bold();
                                    r.RelativeItem().Text(card.ClassSection);
                                });
                                detailsCol.Item().PaddingTop(4).Row(r =>
                                {
                                    r.ConstantItem(120).Text("Date of Birth:").Bold();
                                    r.RelativeItem().Text(card.DateOfBirth ?? "As per school register");
                                });
                                detailsCol.Item().PaddingTop(4).Row(r =>
                                {
                                    r.ConstantItem(120).Text("Parent / Guardian:").Bold();
                                    r.RelativeItem().Text(card.FatherOrGuardianName ?? "N/A");
                                });
                            });

                            // Photo Box
                            row.ConstantItem(90).Height(110).Border(1).BorderColor(Colors.Grey.Medium).Column(photoCol =>
                            {
                                photoCol.Item().Padding(4).AlignCenter().Text("AFFIX PASSPORT").FontSize(8).FontColor(Colors.Grey.Darken1);
                                photoCol.Item().AlignCenter().Text("PHOTO").FontSize(8).FontColor(Colors.Grey.Darken1);
                                photoCol.Item().PaddingTop(12).AlignCenter().Text("& ATTEST BY").FontSize(7).FontColor(Colors.Grey.Darken1);
                                photoCol.Item().AlignCenter().Text("SCHOOL").FontSize(7).FontColor(Colors.Grey.Darken1);
                            });
                        });

                        col.Item().PaddingVertical(10).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);

                        // 3. Examination Schedule Table
                        col.Item().Text("EXAMINATION TIMETABLE & SEATING PLAN").FontSize(10.5f).Bold().FontColor(Colors.Blue.Darken3);
                        col.Item().PaddingTop(6).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(30);  // S.No
                                columns.ConstantColumn(85);  // Date & Day
                                columns.ConstantColumn(105); // Time
                                columns.ConstantColumn(45);  // Code
                                columns.RelativeColumn();    // Subject Name
                                columns.ConstantColumn(60);  // Room
                                columns.ConstantColumn(75);  // Invigilator Sign
                            });

                            // Header
                            table.Header(header =>
                            {
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(4).AlignCenter().Text("#").Bold();
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text("Date").Bold();
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text("Time").Bold();
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(4).AlignCenter().Text("Code").Bold();
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text("Subject").Bold();
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(4).AlignCenter().Text("Room").Bold();
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(4).AlignCenter().Text("Signature").Bold();
                            });

                            int idx = 1;
                            foreach (var s in card.ExamSchedule)
                            {
                                var bg = (idx % 2 == 0) ? Colors.Grey.Lighten4 : Colors.White;
                                table.Cell().Background(bg).Padding(4).AlignCenter().Text(idx.ToString());
                                table.Cell().Background(bg).Padding(4).Text(s.Date);
                                table.Cell().Background(bg).Padding(4).Text(s.Time);
                                table.Cell().Background(bg).Padding(4).AlignCenter().Text(s.SubjectCode);
                                table.Cell().Background(bg).Padding(4).Text(s.SubjectName).Bold();
                                table.Cell().Background(bg).Padding(4).AlignCenter().Text(s.RoomNumber);
                                table.Cell().Background(bg).Padding(4).Text(""); // blank for sign
                                idx++;
                            }
                        });

                        // 4. Important Instructions
                        col.Item().PaddingTop(12).Text("IMPORTANT RULES & INSTRUCTIONS:").FontSize(9).Bold().FontColor(Colors.Red.Darken2);
                        col.Item().PaddingTop(4).Column(instCol =>
                        {
                            foreach (var inst in card.Instructions)
                            {
                                instCol.Item().Row(r =>
                                {
                                    r.ConstantItem(12).Text("•");
                                    r.RelativeItem().Text(inst).FontSize(8.5f);
                                });
                            }
                        });

                        col.Item().PaddingTop(18).Row(sigRow =>
                        {
                            sigRow.RelativeItem().Column(c =>
                            {
                                c.Item().Height(22);
                                c.Item().LineHorizontal(1).LineColor(Colors.Grey.Darken1);
                                c.Item().PaddingTop(4).AlignCenter().Text("Candidate Signature").FontSize(8.5f).Bold();
                            });
                            sigRow.ConstantItem(20);
                            sigRow.RelativeItem().Column(c =>
                            {
                                if (signatures?.ClassTeacherSignature is { Length: > 0 })
                                    c.Item().Height(22).AlignCenter().Image(signatures.ClassTeacherSignature).FitArea();
                                else
                                    c.Item().Height(22);
                                c.Item().LineHorizontal(1).LineColor(Colors.Grey.Darken1);
                                c.Item().PaddingTop(4).AlignCenter().Text("Class Teacher Signature").FontSize(8.5f).Bold();
                            });
                            sigRow.ConstantItem(20);
                            sigRow.RelativeItem().Column(c =>
                            {
                                if (signatures?.ExamControllerSignature is { Length: > 0 })
                                    c.Item().Height(22).AlignCenter().Image(signatures.ExamControllerSignature).FitArea();
                                else
                                    c.Item().Height(22);
                                c.Item().LineHorizontal(1).LineColor(Colors.Grey.Darken1);
                                c.Item().PaddingTop(4).AlignCenter().Text("Controller of Exams").FontSize(8.5f).Bold();
                            });
                            sigRow.ConstantItem(20);
                            sigRow.RelativeItem().Row(pRow =>
                            {
                                pRow.RelativeItem().Column(c =>
                                {
                                    if (signatures?.PrincipalSignature is { Length: > 0 })
                                        c.Item().Height(22).AlignCenter().Image(signatures.PrincipalSignature).FitArea();
                                    else
                                        c.Item().Height(22);
                                    c.Item().LineHorizontal(1).LineColor(Colors.Grey.Darken1);
                                    c.Item().PaddingTop(4).AlignCenter().Text("Principal (with Seal)").FontSize(8.5f).Bold();
                                });
                                if (signatures?.SchoolSeal is { Length: > 0 })
                                {
                                    pRow.ConstantItem(4);
                                    pRow.ConstantItem(30).Height(30).AlignMiddle().Image(signatures.SchoolSeal).FitArea();
                                }
                            });
                        });
                    });
                });
            }
        });

        return document.GeneratePdf();
    }

    public byte[] GenerateStudentIdCardPdf(List<StudentIdCardDto> idCards, PdfSignatureAssets? signatures = null)
    {
        ArgumentNullException.ThrowIfNull(idCards);

        var document = Document.Create(container =>
        {
            // Paginate 4 ID cards per page (2 columns x 2 rows)
            var chunks = idCards.Chunk(4);

            foreach (var chunk in chunks)
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1.5f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(9).FontFamily("Noto Sans", "Arial"));

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                        });

                        foreach (var card in chunk)
                        {
                            table.Cell().Padding(8).Border(1.5f).BorderColor(Colors.Blue.Darken3).Padding(10).Column(col =>
                            {
                                // Header
                                col.Item().Background(Colors.Blue.Darken3).Padding(6).AlignCenter()
                                    .Text(card.SchoolName).FontSize(11).Bold().FontColor(Colors.White);

                                col.Item().PaddingVertical(8).Row(r =>
                                {
                                    // Photo box
                                    r.ConstantItem(60).Height(75).Border(1).BorderColor(Colors.Grey.Medium).AlignCenter().AlignMiddle()
                                        .Text("PHOTO").FontSize(8).FontColor(Colors.Grey.Darken1);

                                    r.ConstantItem(10);

                                    // Info
                                    r.RelativeItem().Column(info =>
                                    {
                                        info.Item().Text(card.StudentName).FontSize(12).Bold().FontColor(Colors.Blue.Darken3);
                                        info.Item().Text($"Adm No: {card.AdmissionNumber} • Roll: {card.RollNumber}").FontSize(9).Bold();
                                        info.Item().Text($"Class: {card.ClassSection}").FontSize(9);
                                        info.Item().Text($"DOB: {card.DateOfBirth ?? "N/A"} • Blood: {card.BloodGroup}").FontSize(8.5f);
                                        info.Item().Text($"Emergency: {card.EmergencyContact}").FontSize(8.5f).Bold().FontColor(Colors.Red.Darken2);
                                    });
                                });

                                col.Item().LineHorizontal(0.5f).LineColor(Colors.Grey.Lighten1);

                                // Footer
                                col.Item().PaddingTop(4).Row(footer =>
                                {
                                    footer.RelativeItem().AlignBottom().Text($"Valid: {card.ValidUntil}").FontSize(7.5f).FontColor(Colors.Grey.Darken2);
                                    footer.RelativeItem().AlignRight().Column(sigCol =>
                                    {
                                        if (signatures?.PrincipalSignature is { Length: > 0 })
                                        {
                                            sigCol.Item().Height(16).AlignRight().Image(signatures.PrincipalSignature).FitArea();
                                        }
                                        sigCol.Item().AlignRight().Text("Principal Signature").FontSize(7.5f).Bold();
                                    });
                                    if (signatures?.SchoolSeal is { Length: > 0 })
                                    {
                                        footer.ConstantItem(4);
                                        footer.ConstantItem(22).Height(22).AlignMiddle().Image(signatures.SchoolSeal).FitArea();
                                    }
                                });
                            });
                        }
                    });
                });
            }
        });

        return document.GeneratePdf();
    }
}
