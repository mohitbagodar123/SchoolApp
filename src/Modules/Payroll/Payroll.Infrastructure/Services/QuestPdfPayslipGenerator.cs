using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using School.Payroll.Application.Common;
using School.Payroll.Contracts.DTOs;
using School.SharedKernel.Primitives;

namespace School.Payroll.Infrastructure.Services;

public class QuestPdfPayslipGenerator : IPayslipPdfGenerator
{
    static QuestPdfPayslipGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GeneratePayslipPdf(
        PayrollLineItemDto item,
        int year,
        int month,
        string schoolName,
        string language = "en",
        PdfSignatureAssets? signatures = null)
    {
        ArgumentNullException.ThrowIfNull(item);

        var isHindi = string.Equals(language, "hi", StringComparison.OrdinalIgnoreCase);
        var title = isHindi ? "वेतन पर्ची (SALARY PAYSLIP)" : "MONTHLY SALARY PAYSLIP";
        var fontFamily = isHindi ? "Noto Sans Devanagari" : "Noto Sans";
        var fallbackFamily = isHindi ? "Noto Sans" : "Noto Sans Devanagari";
        var monthName = new DateTime(year, month, 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture);

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily(fontFamily, fallbackFamily, "Arial"));

                page.Header().Column(col =>
                {
                    col.Item().AlignCenter().Text(schoolName).FontSize(16).Bold().FontColor(Colors.Blue.Darken3);
                    col.Item().AlignCenter().Text($"{title} — {monthName}").FontSize(11).SemiBold().FontColor(Colors.Grey.Darken3);
                    col.Item().PaddingVertical(6).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    col.Spacing(10);

                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text($"{(isHindi ? "कर्मचारी नाम" : "Staff Name")}: {item.StaffName}").Bold();
                            c.Item().Text($"{(isHindi ? "कर्मचारी कोड" : "Employee Code")}: {item.EmployeeCode}");
                            c.Item().Text($"{(isHindi ? "पद" : "Role")}: {item.Role}");
                        });

                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text($"{(isHindi ? "कार्य दिवस" : "Working Days")}: {item.WorkingDays}");
                            c.Item().Text($"{(isHindi ? "उपस्थित / देय दिवस" : "Present / Payable Days")}: {item.PresentDays} / {item.PayableDays}");
                            c.Item().Text($"{(isHindi ? "विलंब / अर्ध-दिवस" : "Lates / Half-Days")}: {item.LateCount} / {item.HalfDays}");
                        });
                    });

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(2);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Blue.Lighten4).Padding(5).Text(isHindi ? "आय (Earnings)" : "Earnings").Bold();
                            header.Cell().Background(Colors.Blue.Lighten4).Padding(5).AlignRight().Text(isHindi ? "राशि (₹)" : "Amount (₹)").Bold();
                            header.Cell().Background(Colors.Red.Lighten4).Padding(5).Text(isHindi ? "कटौती (Deductions)" : "Deductions").Bold();
                            header.Cell().Background(Colors.Red.Lighten4).Padding(5).AlignRight().Text(isHindi ? "राशि (₹)" : "Amount (₹)").Bold();
                        });

                        AddRow(table, isHindi ? "मूल वेतन (Basic)" : "Basic Salary", item.BasicSalary, isHindi ? "अनुपस्थिति कटौती (LOP)" : "Loss of Pay (LOP)", item.LopDeduction);
                        AddRow(table, isHindi ? "मकान किराया भत्ता (HRA)" : "HRA", item.HraAmount, isHindi ? "नियमित कटौती (PF/PT/TDS)" : "Fixed Deductions (PF/PT/TDS)", item.FixedDeductions);
                        AddRow(table, isHindi ? "अन्य भत्ते" : "Other Allowances", item.OtherAllowances, isHindi ? "समायोजन" : "Manual Adjustment", -item.ManualAdjustment);
                    });

                    col.Item().PaddingTop(8).Background(Colors.Grey.Lighten4).Padding(10).Row(row =>
                    {
                        row.RelativeItem().Text($"{(isHindi ? "सकल वेतन (Gross)" : "Gross Salary")}: ₹{item.GrossSalary:N2}").SemiBold();
                        row.RelativeItem().AlignRight().Text($"{(isHindi ? "शुद्ध देय वेतन (Net Pay)" : "Net Payable")}: ₹{item.NetPayable:N2}").FontSize(12).Bold().FontColor(Colors.Green.Darken3);
                    });

                    if (!string.IsNullOrWhiteSpace(item.AdjustmentReason))
                    {
                        col.Item().Text($"{(isHindi ? "टिप्पणी" : "Adjustment Note")}: {item.AdjustmentReason}").FontSize(9).Italic();
                    }

                    // Authorized Signatory & School Seal
                    col.Item().PaddingTop(24).AlignRight().Row(sigRow =>
                    {
                        sigRow.ConstantItem(180).Column(sig =>
                        {
                            var authBytes = signatures?.AuthorizedSignatory ?? signatures?.PrincipalSignature;
                            var authName = !string.IsNullOrWhiteSpace(signatures?.AuthorizedSignatoryName)
                                ? signatures.AuthorizedSignatoryName
                                : signatures?.PrincipalName;
                            if (authBytes is { Length: > 0 })
                            {
                                sig.Item().Height(26).AlignCenter().Image(authBytes).FitArea();
                            }
                            else
                            {
                                sig.Item().Height(26);
                            }
                            sig.Item().BorderTop(1).BorderColor(Colors.Grey.Medium).PaddingTop(3).AlignCenter()
                                .Text(isHindi ? "अधिकृत हस्ताक्षरकर्ता" : "Authorized Signatory")
                                .FontSize(8.5f).FontColor(Colors.Grey.Darken2);
                            if (authBytes is { Length: > 0 })
                            {
                                var cap = string.IsNullOrWhiteSpace(authName) ? "Digitally Signed" : $"Digitally Signed • {authName}";
                                sig.Item().AlignCenter().Text(cap).FontSize(7).FontColor(Colors.Grey.Darken1);
                            }
                        });
                        if (signatures?.SchoolSeal is { Length: > 0 })
                        {
                            sigRow.ConstantItem(8);
                            sigRow.ConstantItem(40).Height(40).AlignMiddle().Image(signatures.SchoolSeal).FitArea();
                        }
                    });
                });

                page.Footer().AlignCenter().Text(isHindi ? "यह कंप्यूटर जनित वेतन पर्ची है।" : "This is a system-generated payslip from Vidyalaya.").FontSize(8).FontColor(Colors.Grey.Darken1);
            });
        });

        return document.GeneratePdf();
    }

    private static void AddRow(TableDescriptor table, string earningLabel, decimal earning, string deductionLabel, decimal deduction)
    {
        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(earningLabel);
        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).AlignRight().Text($"{earning:N2}");
        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(deductionLabel);
        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).AlignRight().Text($"{deduction:N2}");
    }
}
