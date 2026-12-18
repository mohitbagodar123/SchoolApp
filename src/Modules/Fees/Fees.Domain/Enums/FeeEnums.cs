namespace School.Fees.Domain.Enums;

public enum FeeHeadCategory
{
    Tuition = 1,
    Transport = 2,
    Lab = 3,
    Activity = 4,
    Exam = 5,
    Other = 6,
    Annual = 7,
    Admission = 8,
    Sports = 9,
    Technology = 10,
    Library = 11,
    SecurityDeposit = 12
}

public enum InvoiceStatus
{
    Pending = 1,
    Partial = 2,
    Paid = 3,
    Overdue = 4,
    Waived = 5
}

public enum PaymentMethod
{
    UpiIntent = 1,
    NetBanking = 2,
    Card = 3,
    Cash = 4,
    Cheque = 5,
    AdvanceCredit = 6
}

public enum PaymentStatus
{
    Pending = 1,
    Succeeded = 2,
    Failed = 3,
    Refunded = 4,
    PendingVerification = 5
}

public enum CounterSessionStatus
{
    Open = 1,
    Closed = 2
}

public enum CreditEntryType
{
    AdvanceDeposit = 1,
    AppliedToInvoice = 2
}
