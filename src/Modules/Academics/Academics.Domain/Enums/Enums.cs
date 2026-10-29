namespace School.Academics.Domain.Enums;

public enum ExamStatus
{
    Draft = 1,
    Scheduled = 2,
    Ongoing = 3,
    Completed = 4,
    Published = 5
}

public enum MarkSheetStatus
{
    Draft = 1,
    Submitted = 2,
    Approved = 3,
    Published = 4
}

public enum ReportCardStatus
{
    Generated = 1,
    Published = 2
}

public enum GradeScaleType
{
    Letter = 1,
    Point = 2,
    Percentage = 3
}
