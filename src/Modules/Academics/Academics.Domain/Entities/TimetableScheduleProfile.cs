namespace School.Academics.Domain.Entities;

public class TimetableScheduleProfile
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string SessionType { get; set; } = "Regular"; // Regular, Morning, Custom
    public bool IsActive { get; set; }
    public string WorkingDays { get; set; } = "1,2,3,4,5,6";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public List<TimetablePeriodConfig> Periods { get; set; } = [];

    public static List<TimetableScheduleProfile> CreateDefaultProfiles(Guid tenantId, DateTimeOffset now)
    {
        return
        [
            new TimetableScheduleProfile
            {
                Id = Guid.CreateVersion7(),
                TenantId = tenantId,
                Name = "Regular Session",
                SessionType = "Regular",
                IsActive = true,
                WorkingDays = "1,2,3,4,5,6",
                CreatedAt = now,
                UpdatedAt = now,
                Periods =
                [
                    new() { Id = Guid.CreateVersion7(), PeriodNumber = 1, Label = "Period 1", StartTime = "08:30", EndTime = "09:15" },
                    new()
                    {
                        Id = Guid.CreateVersion7(),
                        PeriodNumber = 2,
                        Label = "Period 2",
                        StartTime = "09:15",
                        EndTime = "10:00",
                        BreakAfterLabel = "Short Break",
                        BreakAfterStartTime = "10:00",
                        BreakAfterEndTime = "10:15",
                        IsLunchBreak = false,
                    },
                    new() { Id = Guid.CreateVersion7(), PeriodNumber = 3, Label = "Period 3", StartTime = "10:15", EndTime = "11:00" },
                    new()
                    {
                        Id = Guid.CreateVersion7(),
                        PeriodNumber = 4,
                        Label = "Period 4",
                        StartTime = "11:00",
                        EndTime = "11:45",
                        BreakAfterLabel = "Lunch Break",
                        BreakAfterStartTime = "11:45",
                        BreakAfterEndTime = "12:30",
                        IsLunchBreak = true,
                    },
                    new() { Id = Guid.CreateVersion7(), PeriodNumber = 5, Label = "Period 5", StartTime = "12:30", EndTime = "13:15" },
                    new() { Id = Guid.CreateVersion7(), PeriodNumber = 6, Label = "Period 6", StartTime = "13:15", EndTime = "14:00" },
                    new() { Id = Guid.CreateVersion7(), PeriodNumber = 7, Label = "Period 7", StartTime = "14:00", EndTime = "14:45" },
                    new() { Id = Guid.CreateVersion7(), PeriodNumber = 8, Label = "Period 8", StartTime = "14:45", EndTime = "15:30" },
                ],
            },
            new TimetableScheduleProfile
            {
                Id = Guid.CreateVersion7(),
                TenantId = tenantId,
                Name = "Morning / Summer Session",
                SessionType = "Morning",
                IsActive = false,
                WorkingDays = "1,2,3,4,5,6",
                CreatedAt = now,
                UpdatedAt = now,
                Periods =
                [
                    new() { Id = Guid.CreateVersion7(), PeriodNumber = 1, Label = "Period 1", StartTime = "07:30", EndTime = "08:05" },
                    new()
                    {
                        Id = Guid.CreateVersion7(),
                        PeriodNumber = 2,
                        Label = "Period 2",
                        StartTime = "08:05",
                        EndTime = "08:40",
                        BreakAfterLabel = "Short Break",
                        BreakAfterStartTime = "08:40",
                        BreakAfterEndTime = "08:50",
                        IsLunchBreak = false,
                    },
                    new() { Id = Guid.CreateVersion7(), PeriodNumber = 3, Label = "Period 3", StartTime = "08:50", EndTime = "09:25" },
                    new()
                    {
                        Id = Guid.CreateVersion7(),
                        PeriodNumber = 4,
                        Label = "Period 4",
                        StartTime = "09:25",
                        EndTime = "10:00",
                        BreakAfterLabel = "Lunch Break",
                        BreakAfterStartTime = "10:00",
                        BreakAfterEndTime = "10:25",
                        IsLunchBreak = true,
                    },
                    new() { Id = Guid.CreateVersion7(), PeriodNumber = 5, Label = "Period 5", StartTime = "10:25", EndTime = "11:00" },
                    new() { Id = Guid.CreateVersion7(), PeriodNumber = 6, Label = "Period 6", StartTime = "11:00", EndTime = "11:35" },
                    new() { Id = Guid.CreateVersion7(), PeriodNumber = 7, Label = "Period 7", StartTime = "11:35", EndTime = "12:10" },
                    new() { Id = Guid.CreateVersion7(), PeriodNumber = 8, Label = "Period 8", StartTime = "12:10", EndTime = "12:45" },
                ],
            },
        ];
    }
}

public class TimetablePeriodConfig
{
    public Guid Id { get; set; }
    public int PeriodNumber { get; set; }
    public string Label { get; set; } = string.Empty;
    public string StartTime { get; set; } = "08:30";
    public string EndTime { get; set; } = "09:15";
    public string? BreakAfterLabel { get; set; }
    public string? BreakAfterStartTime { get; set; }
    public string? BreakAfterEndTime { get; set; }
    public bool IsLunchBreak { get; set; }
}
