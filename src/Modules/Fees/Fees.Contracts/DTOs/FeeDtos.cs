namespace School.Fees.Contracts.DTOs;

public record FeeHeadItemDto(
    string HeadName,
    string Category,
    decimal Amount,
    bool IsMandatory = true);

public record FeeStructureDto(
    Guid Id,
    Guid AcademicYearId,
    Guid ClassRoomId,
    string ClassName,
    string TermName,
    DateOnly DueDate,
    string UpiVpa,
    decimal TotalAmount,
    bool IsActive,
    List<FeeHeadItemDto> Items);

public record FeePaymentDto(
    Guid Id,
    Guid FeeInvoiceId,
    Guid StudentId,
    decimal Amount,
    string Method,
    string Status,
    string MerchantTransactionRef,
    string? ProviderTransactionId,
    string? UpiIntentUri,
    string? ReceiptNumber,
    string? VerificationHash,
    DateTimeOffset? PaidAt,
    string? Notes);

public record FeeInvoiceDto(
    Guid Id,
    Guid? FeeStructureId,
    Guid StudentId,
    string StudentName,
    string AdmissionNumber,
    string ClassName,
    string InvoiceNumber,
    string TermName,
    DateOnly DueDate,
    string UpiVpa,
    decimal SubtotalAmount,
    decimal ConcessionAmount,
    decimal LateFeeAmount,
    decimal NetAmount,
    decimal PaidAmount,
    decimal BalanceAmount,
    string Status,
    List<FeeHeadItemDto> LineItems,
    List<FeePaymentDto> Payments);

public record UpiPaymentIntentDto(
    Guid PaymentId,
    Guid InvoiceId,
    decimal Amount,
    string MerchantTransactionRef,
    string UpiIntentUri,
    string PayeeVpa,
    string PayeeName);

public record FeeSummaryDto(
    int TotalInvoices,
    int PaidInvoices,
    int PendingInvoices,
    decimal TotalBilled,
    decimal TotalCollected,
    decimal TotalOutstanding);

public record ClassFeeSummaryDto(
    string ClassName,
    int TotalInvoices,
    int PaidInvoices,
    int PendingInvoices,
    decimal TotalBilled,
    decimal TotalCollected,
    decimal TotalOutstanding,
    double CollectionPercentage);
