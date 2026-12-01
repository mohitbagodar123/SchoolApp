using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using School.Fees.Application.Common;
using School.Fees.Contracts.DTOs;

namespace School.Fees.Infrastructure.Services;

public class QuestPdfFeeReceiptGenerator : IFeeReceiptPdfGenerator
{
    static QuestPdfFeeReceiptGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GenerateReceiptPdf(FeeInvoiceDto invoice, FeePaymentDto payment, string schoolName, string language = "en")
    {
        ArgumentNullException.ThrowIfNull(invoice);
        ArgumentNullException.ThrowIfNull(payment);

        var isHindi = string.Equals(language, "hi", StringComparison.OrdinalIgnoreCase);
        var title = isHindi ? "शुल्क रसीद (FEE RECEIPT)" : "OFFICIAL FEE RECEIPT";
        var fontFamily = isHindi ? "Noto Sans Devanagari" : "Noto Sans";
        var fallbackFamily = isHindi ? "Noto Sans" : "Noto Sans Devanagari";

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
                    col.Item().AlignCenter().Text(title).FontSize(12).SemiBold().FontColor(Colors.Grey.Darken3);
                    col.Item().PaddingVertical(6).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                });

                page.Content().Column(col =>
                {
                    col.Item().PaddingBottom(10).Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn(1);
                            cols.RelativeColumn(2);
                            cols.RelativeColumn(1);
                            cols.RelativeColumn(2);
                        });

                        table.Cell().Text(isHindi ? "रसीद संख्या" : "Receipt No").Bold();
                        table.Cell().Text(payment.ReceiptNumber ?? "-");
                        table.Cell().Text(isHindi ? "चालान संख्या" : "Invoice No").Bold();
                        table.Cell().Text(invoice.InvoiceNumber);

                        table.Cell().Text(isHindi ? "छात्र का नाम" : "Student").Bold();
                        table.Cell().Text(invoice.StudentName);
                        table.Cell().Text(isHindi ? "प्रवेश संख्या" : "Admission No").Bold();
                        table.Cell().Text(invoice.AdmissionNumber);

                        table.Cell().Text(isHindi ? "कक्षा" : "Class").Bold();
                        table.Cell().Text(invoice.ClassName);
                        table.Cell().Text(isHindi ? "सत्र / अवधि" : "Term").Bold();
                        table.Cell().Text(invoice.TermName);

                        table.Cell().Text(isHindi ? "भुगतान माध्यम" : "Method").Bold();
                        table.Cell().Text(payment.Method);
                        table.Cell().Text(isHindi ? "दिनांक" : "Paid On").Bold();
                        table.Cell().Text(payment.PaidAt?.ToString("dd-MMM-yyyy HH:mm 'UTC'") ?? "-");
                    });

                    col.Item().PaddingBottom(10).Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn(3);
                            cols.RelativeColumn(1.5f);
                            cols.RelativeColumn(1.5f);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text(isHindi ? "शुल्क मद" : "Fee Head").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text(isHindi ? "श्रेणी" : "Category").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text(isHindi ? "राशि (INR)" : "Amount (INR)").Bold();
                        });

                        foreach (var item in invoice.LineItems)
                        {
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(4).Text(item.HeadName);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(4).Text(item.Category);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(4).AlignRight().Text($"₹ {item.Amount:N2}");
                        }
                    });

                    col.Item().AlignRight().Column(totals =>
                    {
                        totals.Item().Text($"Invoice Net Total: ₹ {invoice.NetAmount:N2}");
                        totals.Item().Text($"Amount Paid (This Receipt): ₹ {payment.Amount:N2}").Bold().FontSize(12).FontColor(Colors.Green.Darken2);
                        totals.Item().Text($"Remaining Balance: ₹ {invoice.BalanceAmount:N2}");
                    });

                    col.Item().PaddingTop(16).Background(Colors.Grey.Lighten4).Padding(10).Column(ver =>
                    {
                        ver.Item().Text("Digital Verification").Bold().FontSize(9);
                        ver.Item().Text($"Merchant Ref: {payment.MerchantTransactionRef}").FontSize(8);
                        ver.Item().Text($"Gateway / Ref ID: {payment.ProviderTransactionId ?? "-"}").FontSize(8);
                        ver.Item().Text($"SHA-256 Receipt Signature: {payment.VerificationHash ?? "-"}").FontSize(8);
                    });
                });

                page.Footer().AlignCenter().Text("Computer-generated receipt by Vidyalaya School Management Platform").FontSize(8).FontColor(Colors.Grey.Medium);
            });
        });

        return document.GeneratePdf();
    }
}
