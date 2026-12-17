using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using School.Academics.Application.Commands.Timetable;
using School.Academics.Application.Queries.AdmitCards;
using School.Academics.Application.Queries.Timetable;
using School.Academics.Contracts.DTOs;
using School.Academics.Domain.Entities;
using School.Academics.Domain.Enums;
using School.Records.Contracts;
using School.Records.Contracts.DTOs;
using School.Tenancy.Contracts;
using School.Tenancy.Contracts.DTOs;
using Xunit;

namespace School.Academics.Tests;

public class TimetableAndAdmitCardTests
{
    [Fact]
    public async Task UpsertTimetableSlot_WhenTeacherHasClash_ShouldReturnConflict()
    {
        // Arrange
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var teacherStaffId = Guid.CreateVersion7();
        var academicYearId = Guid.CreateVersion7();
        var classRoomId = Guid.CreateVersion7();
        var section1Id = Guid.CreateVersion7();
        var section2Id = Guid.CreateVersion7();
        var subjectId = Guid.CreateVersion7();

        var handler = new UpsertTimetableSlotCommandHandler(db, tenantContext);

        // 1. Create slot for Section 1, Monday Period 2
        var firstSlotResult = await handler.HandleAsync(new UpsertTimetableSlotCommand(
            null,
            academicYearId,
            classRoomId,
            section1Id,
            DayOfWeek.Monday,
            2,
            "09:15",
            "10:00",
            subjectId,
            "Mathematics",
            "041",
            teacherStaffId,
            "Sunita Sharma",
            "Room 101"));

        firstSlotResult.IsSuccess.Should().BeTrue();

        // 2. Attempt to assign SAME teacher to Section 2 on Monday Period 2 (Clash!)
        var clashResult = await handler.HandleAsync(new UpsertTimetableSlotCommand(
            null,
            academicYearId,
            classRoomId,
            section2Id,
            DayOfWeek.Monday,
            2,
            "09:15",
            "10:00",
            subjectId,
            "Mathematics",
            "041",
            teacherStaffId,
            "Sunita Sharma",
            "Room 102"));

        clashResult.IsSuccess.Should().BeFalse();
        clashResult.Error.Code.Should().Be("TEACHER_SCHEDULE_CLASH");
    }

    [Fact]
    public async Task AssignSubstitution_ShouldSucceedAndPersist()
    {
        // Arrange
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var originalTeacherId = Guid.CreateVersion7();
        var substituteTeacherId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var handler = new AssignTeacherSubstitutionCommandHandler(db, tenantContext);

        var result = await handler.HandleAsync(new AssignTeacherSubstitutionCommand(
            today,
            null,
            sectionId,
            3,
            "Science",
            originalTeacherId,
            "Rajesh Kumar",
            substituteTeacherId,
            "Anita Deshmukh",
            "Medical Leave"));

        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be("Assigned");
        result.Value.SubstituteTeacherName.Should().Be("Anita Deshmukh");
    }

    [Fact]
    public async Task GetAdmitCardData_ShouldReturnStructuredAdmitCardAndSchedule()
    {
        // Arrange
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var academicYearId = Guid.CreateVersion7();
        var classRoomId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();
        var subjectId = Guid.CreateVersion7();
        var studentId = Guid.CreateVersion7();

        // Seed Exam with 1 Subject
        var exam = Exam.Create(
            tenantId,
            academicYearId,
            null,
            "Half Yearly Examination 2026",
            "HY2026",
            new DateOnly(2026, 9, 15),
            new DateOnly(2026, 9, 30));
        exam.Publish();
        exam.AddSubject(ExamSubject.Create(
            tenantId,
            exam.Id,
            subjectId,
            classRoomId,
            100,
            33,
            1,
            1));
        db.Exams.Add(exam);
        await db.SaveChangesAsync();

        var studentDir = new TestStudentDirectory
        {
            Students =
            [
                new StudentSummaryDto(
                    studentId,
                    "DPS/2026/001",
                    "Aarav",
                    "Sharma",
                    "Aarav Sharma",
                    classRoomId,
                    sectionId,
                    "101",
                    null,
                    true)
            ]
        };

        var subjectDir = new TestSubjectDirectory
        {
            Subjects =
            [
                new SubjectDto(subjectId, "Mathematics", "041", false)
            ]
        };

        var tenantService = new TestTenantService();

        var handler = new GetAdmitCardDataQueryHandler(
            db,
            tenantContext,
            studentDir,
            subjectDir,
            tenantService);

        // Act
        var result = await handler.HandleAsync(new GetAdmitCardDataQuery(exam.Id, sectionId, studentId));

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().ContainSingle();
        var card = result.Value[0];
        card.StudentName.Should().Be("Aarav Sharma");
        card.AdmissionNumber.Should().Be("DPS/2026/001");
        card.RollNumber.Should().Be("101");
        card.ExamTitle.Should().Be("Half Yearly Examination 2026");
        card.ExamSchedule.Should().ContainSingle();
        card.ExamSchedule[0].SubjectName.Should().Be("Mathematics");
        card.ExamSchedule[0].SubjectCode.Should().Be("041");
        card.Instructions.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetAdmitCardData_ShouldFilterElectivesToStudentSelection()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var yearId = Guid.CreateVersion7();
        var classRoomId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();
        var studentAId = Guid.CreateVersion7();
        var studentBId = Guid.CreateVersion7();
        var mathId = Guid.CreateVersion7();
        var csId = Guid.CreateVersion7();

        var exam = Exam.Create(tenantId, yearId, Guid.CreateVersion7(), "Final Exam", "FIN-26",
            new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 15));
        exam.AddSubject(ExamSubject.Create(tenantId, exam.Id, mathId, classRoomId, 100, 33, 1, 1, new DateOnly(2026, 3, 2)));
        exam.AddSubject(ExamSubject.Create(tenantId, exam.Id, csId, classRoomId, 100, 33, 1, 2, new DateOnly(2026, 3, 4)));
        db.Exams.Add(exam);
        await db.SaveChangesAsync();

        var studentDir = new TestStudentDirectory
        {
            Students =
            [
                new StudentSummaryDto(studentAId, "ADM-1", "Aarav", "S", "Aarav S", classRoomId, sectionId, "1", null, true),
                new StudentSummaryDto(studentBId, "ADM-2", "Diya", "K", "Diya K", classRoomId, sectionId, "2", null, true)
            ],
            ElectivesByStudent = new Dictionary<Guid, HashSet<Guid>>
            {
                [studentAId] = [csId]
            }
        };

        var subjectDir = new TestSubjectDirectory
        {
            Subjects =
            [
                new SubjectDto(mathId, "Mathematics", "041", false),
                new SubjectDto(csId, "Computer Science", "083", true)
            ]
        };

        var handler = new GetAdmitCardDataQueryHandler(db, tenantContext, studentDir, subjectDir, new TestTenantService());
        var result = await handler.HandleAsync(new GetAdmitCardDataQuery(exam.Id, sectionId));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(2);
        result.Value.Single(c => c.StudentId == studentAId).ExamSchedule.Select(s => s.SubjectCode).Should().BeEquivalentTo(["041", "083"]);
        result.Value.Single(c => c.StudentId == studentBId).ExamSchedule.Select(s => s.SubjectCode).Should().BeEquivalentTo(["041"]);
    }

    [Fact]
    public async Task GetStudentIdCardsData_ShouldReturnFormattedIdCards()
    {
        // Arrange
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var sectionId = Guid.CreateVersion7();
        var studentId = Guid.CreateVersion7();

        var studentDir = new TestStudentDirectory
        {
            Students =
            [
                new StudentSummaryDto(
                    studentId,
                    "DPS/2026/001",
                    "Aarav",
                    "Sharma",
                    "Aarav Sharma",
                    Guid.NewGuid(),
                    sectionId,
                    "101",
                    null,
                    true)
            ]
        };

        var tenantService = new TestTenantService();
        var handler = new GetStudentIdCardsDataQueryHandler(tenantContext, studentDir, tenantService);

        // Act
        var result = await handler.HandleAsync(new GetStudentIdCardsDataQuery(sectionId, studentId));

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().ContainSingle();
        var idCard = result.Value[0];
        idCard.StudentName.Should().Be("Aarav Sharma");
        idCard.AdmissionNumber.Should().Be("DPS/2026/001");
        idCard.RollNumber.Should().Be("101");
        idCard.SchoolName.Should().Be("Delhi Public School");
    }

    [Fact]
    public async Task GetTimetableSchedules_ShouldSeedRegularAndMorningDefaults_WhenNoneExist()
    {
        var (db, _, tenantContext) = TestContextFactory.CreateInMemory();
        var handler = new GetTimetableSchedulesQueryHandler(db, tenantContext);

        var result = await handler.HandleAsync(new GetTimetableSchedulesQuery());

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(2);
        result.Value.Should().Contain(s => s.SessionType == "Regular" && s.IsActive);
        result.Value.Should().Contain(s => s.SessionType == "Morning" && !s.IsActive);
    }

    [Fact]
    public async Task ActivateTimetableSchedule_ShouldUpdateProjectedSectionTimetableTimes()
    {
        var (db, _, tenantContext) = TestContextFactory.CreateInMemory();
        var schedulesHandler = new GetTimetableSchedulesQueryHandler(db, tenantContext);
        var schedulesResult = await schedulesHandler.HandleAsync(new GetTimetableSchedulesQuery());
        var morningProfile = schedulesResult.Value.Single(s => s.SessionType == "Morning");

        var sectionId = Guid.CreateVersion7();
        var slotHandler = new UpsertTimetableSlotCommandHandler(db, tenantContext);
        await slotHandler.HandleAsync(new UpsertTimetableSlotCommand(
            null,
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            sectionId,
            DayOfWeek.Monday,
            1,
            "08:30",
            "09:15",
            Guid.CreateVersion7(),
            "Science",
            "086",
            Guid.CreateVersion7(),
            "Anita Verma",
            "Lab 1"));

        var activateHandler = new ActivateTimetableScheduleCommandHandler(db, tenantContext);
        var activateResult = await activateHandler.HandleAsync(new ActivateTimetableScheduleCommand(morningProfile.Id));
        activateResult.IsSuccess.Should().BeTrue();
        activateResult.Value.IsActive.Should().BeTrue();

        var queryHandler = new GetSectionTimetableQueryHandler(db, tenantContext);
        var slotsResult = await queryHandler.HandleAsync(new GetSectionTimetableQuery(sectionId));

        slotsResult.IsSuccess.Should().BeTrue();
        slotsResult.Value.Should().ContainSingle();
        slotsResult.Value[0].StartTime.Should().Be("07:30");
        slotsResult.Value[0].EndTime.Should().Be("08:05");
    }
}

public class TestSubjectDirectory : ISubjectDirectory
{
    public List<SubjectDto> Subjects { get; set; } = [];

    public Task<SubjectDto?> GetSubjectByIdAsync(Guid tenantId, Guid subjectId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Subjects.FirstOrDefault(subject => subject.Id == subjectId));
    }

    public Task<List<SubjectDto>> GetSubjectsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Subjects);
    }
}
