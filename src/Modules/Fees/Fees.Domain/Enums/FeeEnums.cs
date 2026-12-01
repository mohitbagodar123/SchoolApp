namespace School.Fees.Domain.Enums;

public enum FeeHeadCategory
{
    Tuition = 1,
    Transport = 2,
    Lab = 3,
    Activity = 4,
    Exam = 5,
    Other = 6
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
    Cheque = 5
}

public enum PaymentStatus
{
    Pending = 1,
    Succeeded = 2,
    Failed = 3,
    Refunded = 4
}
