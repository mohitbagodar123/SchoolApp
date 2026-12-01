namespace School.Academics.Contracts.DTOs;

public record ExamScheduleItemDto(
    string SubjectName,
    string SubjectCode,
    string Date,
    string Day,
    string Time,
    string RoomNumber,
    decimal MaxMarks);

public record StudentAdmitCardDto(
    Guid StudentId,
    string StudentName,
    string AdmissionNumber,
    string RollNumber,
    string ClassSection,
    string? DateOfBirth,
    string? Gender,
    string? FatherOrGuardianName,
    string? PhotoUrl,
    string SchoolName,
    string SchoolBoard,
    string SchoolCode,
    string ExamTitle,
    string ExamCode,
    string AcademicSession,
    List<ExamScheduleItemDto> ExamSchedule,
    List<string> Instructions);

public record StudentIdCardDto(
    Guid StudentId,
    string StudentName,
    string AdmissionNumber,
    string RollNumber,
    string ClassSection,
    string? DateOfBirth,
    string BloodGroup,
    string EmergencyContact,
    string Address,
    string SchoolName,
    string SchoolContact,
    string ValidUntil);
