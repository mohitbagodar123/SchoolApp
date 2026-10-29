using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using School.Academics.Application.Commands;
using School.Academics.Contracts.Events;
using School.Academics.Domain.Entities;
using School.Academics.Domain.Enums;
using School.Academics.Infrastructure.Services;
using School.Records.Contracts.DTOs;
using Xunit;

namespace School.Academics.Tests;

public class GradingAndReportCardTests
{
    [Theory]
    [InlineData(95, "A1", 10.0)]
    [InlineData(91, "A1", 10.0)]
    [InlineData(85, "A2", 9.0)]
    [InlineData(75, "B1", 8.0)]
    [InlineData(65, "B2", 7.0)]
    [InlineData(55, "C1", 6.0)]
    [InlineData(45, "C2", 5.0)]
    [InlineData(35, "D", 4.0)]
    [InlineData(25, "E1", 0.0)]
    [InlineData(10, "E2", 0.0)]
    public void GradeScale_CbseDefault_CalculatesCorrectGrade(decimal percentage, string expectedGrade, decimal expectedPoint)
    {
        var scale = GradeScale.Create(Guid.CreateVersion7(), "CBSE", GradeScaleType.Letter, true);

        var (grade, point) = scale.GetGrade(percentage);

        grade.Should().Be(expectedGrade);
        point.Should().Be(expectedPoint);
    }

    [Fact]
    public void MarkEntry_AbsentOrExempt_MarksObtainedIsNull()
    {
        var tenantId = Guid.CreateVersion7();
        var sheetId = Guid.CreateVersion7();
        var studentId = Guid.CreateVersion7();

        var absentEntry = MarkEntry.Create(tenantId, sheetId, studentId, 85m, isAbsent: true, isExempt: false);
        absentEntry.IsAbsent.Should().BeTrue();
        absentEntry.MarksObtained.Should().BeNull();

        var exemptEntry = MarkEntry.Create(tenantId, sheetId, studentId, 85m, isAbsent: false, isExempt: true);
        exemptEntry.IsExempt.Should().BeTrue();
        exemptEntry.MarksObtained.Should().BeNull();
    }

    [Fact]
    public async Task GenerateReportCards_CalculatesAggregatesAndRanks()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var adminUser = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var studentDirectory = new TestStudentDirectory();
        var tenantService = new TestTenantService();
        var attendanceService = new TestAttendanceService();
        var pdfGenerator = new QuestPdfReportCardGenerator();
        var outboxWriter = new TestOutboxWriter();

        var academicYearId = Guid.CreateVersion7();
        var classRoomId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();
        var student1Id = Guid.CreateVersion7();
        var student2Id = Guid.CreateVersion7();

        studentDirectory.Students.AddRange([
            new StudentSummaryDto(student1Id, "DPS-001", "Aarav", "Sharma", "Aarav Sharma", classRoomId, sectionId, "1", null, true),
            new StudentSummaryDto(student2Id, "DPS-002", "Diya", "Patel", "Diya Patel", classRoomId, sectionId, "2", null, true)
        ]);

        var exam = Exam.Create(tenantId, academicYearId, null, "Annual Examination", "ANNUAL",
            DateOnly.FromDateTime(DateTime.Today), DateOnly.FromDateTime(DateTime.Today.AddDays(7)));
        db.Exams.Add(exam);

        var mathSubject = ExamSubject.Create(tenantId, exam.Id, Guid.CreateVersion7(), classRoomId, 100m, 33m);
        var sciSubject = ExamSubject.Create(tenantId, exam.Id, Guid.CreateVersion7(), classRoomId, 100m, 33m);
        exam.AddSubject(mathSubject);
        exam.AddSubject(sciSubject);
        db.ExamSubjects.AddRange(mathSubject, sciSubject);

        // MarkSheet for Math (published)
        var mathSheet = MarkSheet.Create(tenantId, mathSubject.Id, sectionId);
        mathSheet.Submit(Guid.CreateVersion7(), DateTimeOffset.UtcNow);
        mathSheet.Approve(Guid.CreateVersion7(), DateTimeOffset.UtcNow);
        mathSheet.Publish(adminUser.UserId!.Value, DateTimeOffset.UtcNow);
        db.MarkSheets.Add(mathSheet);

        var mathEntry1 = MarkEntry.Create(tenantId, mathSheet.Id, student1Id);
        mathEntry1.Update(90m, false, false, null, 1, adminUser.UserId.Value);
        var mathEntry2 = MarkEntry.Create(tenantId, mathSheet.Id, student2Id);
        mathEntry2.Update(70m, false, false, null, 1, adminUser.UserId.Value);
        mathSheet.AddEntry(mathEntry1);
        mathSheet.AddEntry(mathEntry2);
        db.MarkEntries.AddRange(mathEntry1, mathEntry2);

        // MarkSheet for Science (published)
        var sciSheet = MarkSheet.Create(tenantId, sciSubject.Id, sectionId);
        sciSheet.Submit(Guid.CreateVersion7(), DateTimeOffset.UtcNow);
        sciSheet.Approve(Guid.CreateVersion7(), DateTimeOffset.UtcNow);
        sciSheet.Publish(adminUser.UserId!.Value, DateTimeOffset.UtcNow);
        db.MarkSheets.Add(sciSheet);

        var sciEntry1 = MarkEntry.Create(tenantId, sciSheet.Id, student1Id);
        sciEntry1.Update(95m, false, false, null, 1, adminUser.UserId.Value);
        var sciEntry2 = MarkEntry.Create(tenantId, sciSheet.Id, student2Id);
        sciEntry2.Update(75m, false, false, null, 1, adminUser.UserId.Value);
        sciSheet.AddEntry(sciEntry1);
        sciSheet.AddEntry(sciEntry2);
        db.MarkEntries.AddRange(sciEntry1, sciEntry2);

        await db.SaveChangesAsync();

        var handler = new GenerateReportCardsCommandHandler(
            db,
            tenantContext,
            studentDirectory,
            tenantService,
            attendanceService,
            pdfGenerator,
            outboxWriter,
            NullLogger<GenerateReportCardsCommandHandler>.Instance);

        var command = new GenerateReportCardsCommand(exam.Id, sectionId);
        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(2);

        // Student 1: (90 + 95) / 200 = 185 / 200 = 92.5% -> Rank 1
        var card1 = result.Value.First(r => r.StudentId == student1Id);
        card1.TotalMarksObtained.Should().Be(185m);
        card1.MaxPossibleMarks.Should().Be(200m);
        card1.Percentage.Should().Be(92.5m);
        card1.OverallGrade.Should().Be("A1");
        card1.Rank.Should().Be(1);

        // Student 2: (70 + 75) / 200 = 145 / 200 = 72.5% -> Rank 2
        var card2 = result.Value.First(r => r.StudentId == student2Id);
        card2.TotalMarksObtained.Should().Be(145m);
        card2.MaxPossibleMarks.Should().Be(200m);
        card2.Percentage.Should().Be(72.5m);
        card2.OverallGrade.Should().Be("B1");
        card2.Rank.Should().Be(2);

        outboxWriter.EnqueuedEvents.Should().HaveCount(2);
        outboxWriter.EnqueuedEvents.All(e => e.Event is ReportCardGeneratedEvent).Should().BeTrue();
    }

    [Fact]
    public void QuestPdfReportCardGenerator_RendersValidPdfBytes()
    {
        var generator = new QuestPdfReportCardGenerator();

        var model = new School.Academics.Contracts.DTOs.ReportCardDetailDto(
            Id: Guid.CreateVersion7(),
            StudentId: Guid.CreateVersion7(),
            StudentName: "Aarav Sharma",
            AdmissionNumber: "DPS-2026-001",
            RollNumber: "12",
            ClassName: "Class 10",
            SectionName: "Section A",
            SchoolName: "Delhi Public School, R.K. Puram",
            SchoolBoard: "CBSE",
            AcademicYearName: "2026-2027",
            ExamName: "Final Board Evaluation",
            Version: 1,
            Subjects:
            [
                new("English Communicative", "ENG101", 100m, 33m, 92m, false, false, "A1", 10.0m, "Excellent"),
                new("Mathematics Standard", "MATH101", 100m, 33m, 98m, false, false, "A1", 10.0m, "Outstanding"),
                new("Science", "SCI101", 100m, 33m, 88m, false, false, "A2", 9.0m, "Good"),
                new("Social Science", "SST101", 100m, 33m, 85m, false, false, "A2", 9.0m, "Good"),
                new("Hindi Course A", "HIN101", 100m, 33m, 90m, false, false, "A1", 10.0m, "Very Good")
            ],
            TotalMarksObtained: 453m,
            MaxPossibleMarks: 500m,
            Percentage: 90.6m,
            OverallGrade: "A1",
            Rank: 1,
            AttendanceDaysTotal: 200,
            AttendanceDaysPresent: 194,
            AttendancePercentage: 97.0m,
            TeacherRemarks: "Aarav displays exemplary diligence and academic excellence.",
            PrincipalRemarks: "Promoted to Class 11 with Distinction.",
            PublishedAt: DateTimeOffset.UtcNow,
            FirstReadAt: null);

        var pdfBytes = generator.GeneratePdf(model, "en");

        pdfBytes.Should().NotBeNull();
        pdfBytes.Length.Should().BeGreaterThan(1000);

        // PDF starts with %PDF- (ASCII: 0x25, 0x50, 0x44, 0x46, 0x2D)
        pdfBytes[0].Should().Be(0x25);
        pdfBytes[1].Should().Be(0x50);
        pdfBytes[2].Should().Be(0x44);
        pdfBytes[3].Should().Be(0x46);
        pdfBytes[4].Should().Be(0x2D);
    }

    [Fact]
    public async Task MarkReportCardAsRead_FirstTime_RecordsTimestamp()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var studentUser = new TestCurrentUser { TenantId = tenantId, Role = "Student" };

        var studentId = Guid.CreateVersion7();
        var academicYearId = Guid.CreateVersion7();
        var examId = Guid.CreateVersion7();

        var card = ReportCard.Create(
            tenantId,
            studentId,
            academicYearId,
            null,
            examId,
            1,
            450m,
            500m,
            90m,
            "A1",
            1,
            200,
            185,
            92.5m,
            "Well done",
            "storage/cards/card1.pdf");
        card.Publish(DateTimeOffset.UtcNow);
        db.ReportCards.Add(card);
        await db.SaveChangesAsync();

        var handler = new MarkReportCardReadCommandHandler(db, tenantContext, studentUser);
        var command = new MarkReportCardReadCommand(card.Id);

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();

        var saved = await db.ReportCards.FirstAsync(r => r.Id == card.Id);
        saved.FirstReadAt.Should().NotBeNull();
        var initialReadAt = saved.FirstReadAt;

        // Calling again should keep the original FirstReadAt
        await Task.Delay(10);
        await handler.HandleAsync(command, CancellationToken.None);

        var savedAgain = await db.ReportCards.FirstAsync(r => r.Id == card.Id);
        savedAgain.FirstReadAt.Should().Be(initialReadAt);
    }
}
