using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using School.Fees.Application.Common;
using School.Fees.Contracts.DTOs;
using School.SharedKernel.Primitives;

namespace School.Fees.Infrastructure.Services;

public class QuestPdfFeeReceiptGenerator : IFeeReceiptPdfGenerator
{
    private static readonly TimeZoneInfo IstZone = ResolveIstZone();

    static QuestPdfFeeReceiptGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GenerateReceiptPdf(
        FeeInvoiceDto invoice,
        FeePaymentDto payment,
        string schoolName,
        string language = "en",
        FeeReceiptSchoolInfo? schoolInfo = null,
        PdfSignatureAssets? signatures = null)
    {
        ArgumentNullException.ThrowIfNull(invoice);
        ArgumentNullException.ThrowIfNull(payment);

        var isHindi = string.Equals(language, "hi", StringComparison.OrdinalIgnoreCase);
        var fontFamily = isHindi ? "Noto Sans Devanagari" : "Noto Sans";
        var fallbackFamily = isHindi ? "Noto Sans" : "Noto Sans Devanagari";
        var displaySchoolName = !string.IsNullOrWhiteSpace(schoolInfo?.Name) ? schoolInfo.Name : schoolName;
        var paidAtIst = payment.PaidAt.HasValue
            ? TimeZoneInfo.ConvertTime(payment.PaidAt.Value, IstZone)
            : (DateTimeOffset?)null;
        var isFullyPaid = invoice.BalanceAmount <= 0m;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.5f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(9.5f).FontFamily(fontFamily, fallbackFamily, "Arial"));

                page.Header().Element(header => ComposeHeader(header, displaySchoolName, schoolInfo, isHindi, isFullyPaid));
                page.Content().Element(content => ComposeContent(content, invoice, payment, paidAtIst, isHindi, signatures));
                page.Footer().Element(footer => ComposeFooter(footer, isHindi));
            });
        });

        return document.GeneratePdf();
    }

    private static void ComposeHeader(
        IContainer container,
        string schoolName,
        FeeReceiptSchoolInfo? schoolInfo,
        bool isHindi,
        bool isFullyPaid)
    {
        var subtitleParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(schoolInfo?.Board))
            subtitleParts.Add($"{(isHindi ? "बोर्ड" : "Affiliated to")}: {schoolInfo.Board}");
        if (!string.IsNullOrWhiteSpace(schoolInfo?.Code))
            subtitleParts.Add($"{(isHindi ? "विद्यालय कोड" : "School Code")}: {schoolInfo.Code}");

        var contactParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(schoolInfo?.ContactMobile))
            contactParts.Add($"{(isHindi ? "फ़ोन" : "Ph")}: {schoolInfo.ContactMobile}");
        if (!string.IsNullOrWhiteSpace(schoolInfo?.ContactEmail))
            contactParts.Add($"{(isHindi ? "ईमेल" : "Email")}: {schoolInfo.ContactEmail}");

        container.Column(col =>
        {
            col.Item().BorderBottom(1.5f).BorderColor(Colors.Blue.Darken3).PaddingBottom(8).Row(row =>
            {
                row.RelativeItem().Column(left =>
                {
                    left.Item().Text(schoolName).FontSize(17).Bold().FontColor(Colors.Blue.Darken3);
                    if (subtitleParts.Count > 0)
                        left.Item().Text(string.Join("  |  ", subtitleParts)).FontSize(8.5f).FontColor(Colors.Grey.Darken2);
                    if (contactParts.Count > 0)
                        left.Item().Text(string.Join("  |  ", contactParts)).FontSize(8.5f).FontColor(Colors.Grey.Darken1);
                });

                row.ConstantItem(145).AlignRight().Column(right =>
                {
                    right.Item().Background(Colors.Blue.Darken3).PaddingVertical(4).PaddingHorizontal(8).AlignCenter()
                        .Text(isHindi ? "शुल्क रसीद" : "FEE RECEIPT")
                        .FontSize(11).Bold().FontColor(Colors.White);
                    right.Item().PaddingTop(4).AlignCenter()
                        .Background(isFullyPaid ? Colors.Green.Lighten4 : Colors.Orange.Lighten4)
                        .Border(1).BorderColor(isFullyPaid ? Colors.Green.Darken2 : Colors.Orange.Darken2)
                        .PaddingVertical(2).PaddingHorizontal(8)
                        .Text(isFullyPaid
                            ? (isHindi ? "पूर्ण भुगतान (PAID)" : "PAID IN FULL")
                            : (isHindi ? "आंशिक भुगतान (PARTIAL)" : "PARTIAL PAYMENT"))
                        .FontSize(8).Bold().FontColor(isFullyPaid ? Colors.Green.Darken3 : Colors.Orange.Darken3);
                });
            });
            col.Item().PaddingBottom(8);
        });
    }

    private static void ComposeContent(
        IContainer container,
        FeeInvoiceDto invoice,
        FeePaymentDto payment,
        DateTimeOffset? paidAtIst,
        bool isHindi,
        PdfSignatureAssets? signatures)
    {
        var lineItems = invoice.LineItems.Count > 0
            ? invoice.LineItems
            : [new FeeHeadItemDto($"School Fee ({invoice.TermName})", "Tuition", invoice.SubtotalAmount)];

        container.Column(col =>
        {
            // Student & Receipt Metadata Card
            col.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Background(Colors.Grey.Lighten5).Padding(10).Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.RelativeColumn(1.2f);
                    cols.RelativeColumn(2.0f);
                    cols.RelativeColumn(1.2f);
                    cols.RelativeColumn(2.0f);
                });

                AddMetaRow(table,
                    isHindi ? "रसीद संख्या" : "Receipt No", payment.ReceiptNumber ?? "-",
                    isHindi ? "रसीद दिनांक" : "Payment Date", paidAtIst?.ToString("dd-MMM-yyyy hh:mm tt 'IST'", CultureInfo.InvariantCulture) ?? "-",
                    boldLeft: true);
                AddMetaRow(table,
                    isHindi ? "छात्र का नाम" : "Student Name", invoice.StudentName,
                    isHindi ? "प्रवेश संख्या" : "Admission No", invoice.AdmissionNumber);
                AddMetaRow(table,
                    isHindi ? "कक्षा" : "Class", invoice.ClassName,
                    isHindi ? "शुल्क अवधि / सत्र" : "Fee Term", invoice.TermName);
                AddMetaRow(table,
                    isHindi ? "चालान संख्या" : "Invoice No", invoice.InvoiceNumber,
                    isHindi ? "देय तिथि" : "Due Date", invoice.DueDate.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture));
                AddMetaRow(table,
                    isHindi ? "भुगतान माध्यम" : "Payment Mode", payment.Method,
                    isHindi ? "लेनदेन संदर्भ" : "Transaction Ref", payment.ProviderTransactionId ?? payment.MerchantTransactionRef);
            });

            col.Item().PaddingTop(12).Text(isHindi ? "शुल्क संरचना विवरण (Fee Structure Breakdown)" : "Fee Structure & Particulars")
                .FontSize(10.5f).Bold().FontColor(Colors.Blue.Darken3);

            // Itemized Fee Structure Table
            col.Item().PaddingTop(4).Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.ConstantColumn(28);
                    cols.RelativeColumn(3.2f);
                    cols.RelativeColumn(1.6f);
                    cols.RelativeColumn(1.4f);
                });

                table.Header(header =>
                {
                    header.Cell().Background(Colors.Blue.Darken3).Padding(6).Text("#").Bold().FontColor(Colors.White);
                    header.Cell().Background(Colors.Blue.Darken3).Padding(6).Text(isHindi ? "शुल्क मद (Fee Head)" : "Fee Head").Bold().FontColor(Colors.White);
                    header.Cell().Background(Colors.Blue.Darken3).Padding(6).Text(isHindi ? "श्रेणी" : "Category").Bold().FontColor(Colors.White);
                    header.Cell().Background(Colors.Blue.Darken3).Padding(6).AlignRight().Text(isHindi ? "राशि (₹)" : "Amount (₹)").Bold().FontColor(Colors.White);
                });

                for (var i = 0; i < lineItems.Count; i++)
                {
                    var item = lineItems[i];
                    var rowBg = i % 2 == 1 ? Colors.Grey.Lighten5 : Colors.White;
                    table.Cell().Background(rowBg).BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text((i + 1).ToString(CultureInfo.InvariantCulture));
                    table.Cell().Background(rowBg).BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(item.HeadName);
                    table.Cell().Background(rowBg).BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(item.Category);
                    table.Cell().Background(rowBg).BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).AlignRight().Text($"₹ {item.Amount:N2}");
                }
            });

            // Summary: Amount in Words (Left) + Financial Totals (Right)
            col.Item().PaddingTop(10).Row(row =>
            {
                row.RelativeItem(1.3f).PaddingRight(12).Column(left =>
                {
                    left.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Column(wordsBox =>
                    {
                        wordsBox.Item().Text(isHindi ? "शब्दों में भुगतान राशि" : "Amount Paid (In Words)")
                            .FontSize(8.5f).Bold().FontColor(Colors.Grey.Darken2);
                        wordsBox.Item().PaddingTop(2).Text(ConvertAmountToIndianWords(payment.Amount))
                            .FontSize(9).SemiBold().FontColor(Colors.Black);
                    });

                    if (!string.IsNullOrWhiteSpace(payment.Notes))
                    {
                        left.Item().PaddingTop(6).Text($"{(isHindi ? "टिप्पणी" : "Remarks")}: {payment.Notes}")
                            .FontSize(8.5f).FontColor(Colors.Grey.Darken2);
                    }
                });

                row.RelativeItem(1.0f).Border(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Table(totals =>
                {
                    totals.ColumnsDefinition(cols =>
                    {
                        cols.RelativeColumn(1.4f);
                        cols.RelativeColumn(1.0f);
                    });

                    AddTotalRow(totals, isHindi ? "कुल शुल्क (Subtotal)" : "Subtotal", $"₹ {invoice.SubtotalAmount:N2}");
                    if (invoice.ConcessionAmount > 0m)
                        AddTotalRow(totals, isHindi ? "रियायत / छूट (-)" : "Concession (-)", $"- ₹ {invoice.ConcessionAmount:N2}", Colors.Green.Darken2);
                    if (invoice.LateFeeAmount > 0m)
                        AddTotalRow(totals, isHindi ? "विलंब शुल्क (+)" : "Late Fee (+)", $"+ ₹ {invoice.LateFeeAmount:N2}", Colors.Orange.Darken2);

                    AddTotalRow(totals, isHindi ? "देय कुल राशि" : "Net Payable", $"₹ {invoice.NetAmount:N2}", isBold: true);
                    AddTotalRow(totals, isHindi ? "कुल जमा राशि" : "Total Paid to Date", $"₹ {invoice.PaidAmount:N2}");
                    AddTotalRow(totals, isHindi ? "इस रसीद में भुगतान" : "Paid (This Receipt)", $"₹ {payment.Amount:N2}", Colors.Green.Darken3, isBold: true);
                    AddTotalRow(
                        totals,
                        isHindi ? "शेष बकाया राशि" : "Balance Due",
                        invoice.BalanceAmount <= 0m ? (isHindi ? "शून्य (₹ 0.00)" : "NIL (₹ 0.00)") : $"₹ {invoice.BalanceAmount:N2}",
                        invoice.BalanceAmount > 0m ? Colors.Red.Darken2 : Colors.Green.Darken2,
                        isBold: true);
                });
            });

            // Digital Verification + Signatory
            col.Item().PaddingTop(14).Row(row =>
            {
                row.RelativeItem(1.6f).Background(Colors.Grey.Lighten4).Border(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Column(ver =>
                {
                    ver.Item().Text(isHindi ? "डिजिटल सत्यापन (Digital Verification)" : "Digital Verification").Bold().FontSize(8.5f);
                    ver.Item().PaddingTop(2).Text($"Merchant Ref: {payment.MerchantTransactionRef}").FontSize(7.5f).FontColor(Colors.Grey.Darken2);
                    ver.Item().Text($"Gateway / Bank Ref: {payment.ProviderTransactionId ?? "-"}").FontSize(7.5f).FontColor(Colors.Grey.Darken2);
                    ver.Item().Text($"SHA-256 Signature: {payment.VerificationHash ?? "-"}").FontSize(7.5f).FontColor(Colors.Grey.Darken2);
                });

                row.ConstantItem(16);

                row.RelativeItem(0.9f).Border(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Row(sigRow =>
                {
                    sigRow.RelativeItem().Column(sig =>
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
                            .Text(isHindi ? "अधिकृत हस्ताक्षरकर्ता / विद्यालय मुहर" : "Authorized Signatory / School Seal")
                            .FontSize(8).FontColor(Colors.Grey.Darken2);
                        if (authBytes is { Length: > 0 })
                        {
                            var cap = string.IsNullOrWhiteSpace(authName) ? "Digitally Signed" : $"Digitally Signed • {authName}";
                            sig.Item().AlignCenter().Text(cap).FontSize(6.5f).FontColor(Colors.Grey.Darken1);
                        }
                    });
                    if (signatures?.SchoolSeal is { Length: > 0 })
                    {
                        sigRow.ConstantItem(6);
                        sigRow.ConstantItem(36).Height(36).AlignMiddle().Image(signatures.SchoolSeal).FitArea();
                    }
                });
            });
        });
    }

    private static void ComposeFooter(IContainer container, bool isHindi)
    {
        container.BorderTop(1).BorderColor(Colors.Grey.Lighten2).PaddingTop(5).Column(col =>
        {
            col.Item().AlignCenter().Text(isHindi
                    ? "यह कंप्यूटर-जनित रसीद है और इसके लिए भौतिक हस्ताक्षर की आवश्यकता नहीं है। कृपया आयकर (धारा 80C) एवं विद्यालय अभिलेख हेतु सुरक्षित रखें।"
                    : "This is a computer-generated receipt and does not require a physical signature. Please retain for school & tax (Sec 80C) records.")
                .FontSize(7.5f).FontColor(Colors.Grey.Darken1);
        });
    }

    private static void AddMetaRow(
        TableDescriptor table,
        string leftLabel,
        string leftValue,
        string rightLabel,
        string rightValue,
        bool boldLeft = false)
    {
        table.Cell().PaddingVertical(2.5f).Text($"{leftLabel}:").Bold().FontColor(Colors.Grey.Darken2);
        var leftText = table.Cell().PaddingVertical(2.5f).PaddingRight(8).Text(leftValue);
        if (boldLeft) leftText.Bold();

        table.Cell().PaddingVertical(2.5f).Text($"{rightLabel}:").Bold().FontColor(Colors.Grey.Darken2);
        table.Cell().PaddingVertical(2.5f).Text(rightValue);
    }

    private static void AddTotalRow(
        TableDescriptor table,
        string label,
        string value,
        string? valueColor = null,
        bool isBold = false)
    {
        var lbl = table.Cell().PaddingVertical(2).Text(label);
        if (isBold) lbl.Bold();

        var val = table.Cell().PaddingVertical(2).AlignRight().Text(value);
        if (isBold) val.Bold();
        if (valueColor is not null) val.FontColor(valueColor);
    }

    private static string ConvertAmountToIndianWords(decimal amount)
    {
        var wholeRupees = (long)Math.Floor(amount);
        var paise = (int)Math.Round((amount - wholeRupees) * 100m, MidpointRounding.AwayFromZero);

        var rupeeWords = wholeRupees == 0 ? "Zero" : NumberToIndianWords(wholeRupees);
        if (paise > 0)
        {
            return $"Rupees {rupeeWords} and {NumberToIndianWords(paise)} Paise Only";
        }
        return $"Rupees {rupeeWords} Only";
    }

    private static string NumberToIndianWords(long number)
    {
        if (number == 0) return "Zero";

        string[] units =
        [
            "", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten",
            "Eleven", "Twelve", "Thirteen", "Fourteen", "Fifteen", "Sixteen", "Seventeen", "Eighteen", "Nineteen"
        ];
        string[] tens = ["", "", "Twenty", "Thirty", "Forty", "Fifty", "Sixty", "Seventy", "Eighty", "Ninety"];

        string TwoDigits(long n) => n < 20
            ? units[n]
            : $"{tens[n / 10]}{(n % 10 > 0 ? " " + units[n % 10] : string.Empty)}";

        var parts = new List<string>();
        if (number >= 10_000_000)
        {
            parts.Add($"{NumberToIndianWords(number / 10_000_000)} Crore");
            number %= 10_000_000;
        }
        if (number >= 100_000)
        {
            parts.Add($"{TwoDigits(number / 100_000)} Lakh");
            number %= 100_000;
        }
        if (number >= 1_000)
        {
            parts.Add($"{TwoDigits(number / 1_000)} Thousand");
            number %= 1_000;
        }
        if (number >= 100)
        {
            parts.Add($"{units[number / 100]} Hundred");
            number %= 100;
        }
        if (number > 0)
        {
            parts.Add(TwoDigits(number));
        }

        return string.Join(" ", parts);
    }

    private static TimeZoneInfo ResolveIstZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
        }
        catch (TimeZoneNotFoundException)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.Utc;
            }
        }
    }
}
