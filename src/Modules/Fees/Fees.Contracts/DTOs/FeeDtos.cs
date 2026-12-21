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
    List<FeeHeadItemDto> Items,
    int LateFeeGraceDays = 0,
    decimal LateFeeFlatAmount = 0m,
    decimal LateFeePerDayAmount = 0m,
    decimal? LateFeeMaxAmount = null);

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
    string? Notes,
    DateTimeOffset? SubmittedAt = null,
    DateTimeOffset? VerifiedAt = null,
    string? RejectionReason = null);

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

public record ApplyLateFeesResultDto(
    int EvaluatedInvoices,
    int UpdatedInvoices,
    decimal TotalLateFeeAdded);

public record StudentFeeCreditEntryDto(
    Guid Id,
    Guid StudentId,
    string StudentName,
    string AdmissionNumber,
    string EntryType,
    decimal Amount,
    string Method,
    string ReceiptNumber,
    string? ReferenceNo,
    Guid? FeeInvoiceId,
    string? Notes,
    DateTimeOffset OccurredAt);

public record StudentFeeCreditSummaryDto(
    Guid StudentId,
    decimal AvailableBalance,
    List<StudentFeeCreditEntryDto> Entries);

public record CashCounterSessionDto(
    Guid Id,
    Guid OpenedByUserId,
    string OpenedByName,
    DateTimeOffset OpenedAt,
    decimal OpeningCashAmount,
    Guid? ClosedByUserId,
    DateTimeOffset? ClosedAt,
    decimal? DeclaredCashAmount,
    decimal ExpectedCashAmount,
    decimal ExpectedUpiAmount,
    decimal ExpectedCardAmount,
    decimal ExpectedChequeAmount,
    decimal ExpectedNetBankingAmount,
    decimal? VarianceAmount,
    string Status,
    string? Notes);

public record PendingUpiVerificationDto(
    Guid PaymentId,
    Guid InvoiceId,
    Guid StudentId,
    string StudentName,
    string AdmissionNumber,
    string ClassName,
    string InvoiceNumber,
    string TermName,
    decimal Amount,
    string MerchantTransactionRef,
    string UtrNumber,
    string Status,
    DateTimeOffset? SubmittedAt,
    DateTimeOffset? VerifiedAt,
    string? RejectionReason,
    string? Notes);
