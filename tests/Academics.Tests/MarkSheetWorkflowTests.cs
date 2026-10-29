using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using School.Academics.Application.Commands;
using School.Academics.Contracts.DTOs;
using School.Academics.Contracts.Events;
using School.Academics.Domain.Entities;
using School.Academics.Domain.Enums;
using Xunit;

namespace School.Academics.Tests;

public class MarkSheetWorkflowTests
{
    [Fact]
    public async Task CreateExam_WithValidDetails_PersistsExam()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var currentUser = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var handler = new CreateExamCommandHandler(db, tenantContext, currentUser, NullLogger<CreateExamCommandHandler>.Instance);

        var command = new CreateExamCommand(
            Guid.CreateVersion7(),
            null,
            "Term 1 Summative Assessment",
            "Term1",
            DateOnly.FromDateTime(DateTime.Today),
            DateOnly.FromDateTime(DateTime.Today.AddDays(14)));

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("Term 1 Summative Assessment");
        result.Value.Code.Should().Be("TERM1");
        result.Value.Status.Should().Be("Draft");

        var saved = await db.Exams.FirstOrDefaultAsync(e => e.Id == result.Value.Id);
        saved.Should().NotBeNull();
        saved!.Name.Should().Be("Term 1 Summative Assessment");
    }

    [Fact]
    public async Task UpdateMarkSheetEntries_WithinRange_SucceedsAndCalculatesGrades()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var currentUser = new TestCurrentUser { TenantId = tenantId, Role = "Teacher" };
        var studentDirectory = new TestStudentDirectory();

        var examId = Guid.CreateVersion7();
        var subjectId = Guid.CreateVersion7();
        var classRoomId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();
        var student1Id = Guid.CreateVersion7();
        var student2Id = Guid.CreateVersion7();

        var examSubject = ExamSubject.Create(tenantId, examId, subjectId, classRoomId, 100m, 33m);
        db.ExamSubjects.Add(examSubject);

        var markSheet = MarkSheet.Create(tenantId, examSubject.Id, sectionId);
        db.MarkSheets.Add(markSheet);

        var entry1 = MarkEntry.Create(tenantId, markSheet.Id, student1Id);
        var entry2 = MarkEntry.Create(tenantId, markSheet.Id, student2Id);
        markSheet.AddEntry(entry1);
        markSheet.AddEntry(entry2);
        db.MarkEntries.AddRange(entry1, entry2);
        await db.SaveChangesAsync();

        var handler = new UpdateMarkSheetEntriesCommandHandler(
            db,
            tenantContext,
            currentUser,
            studentDirectory,
            NullLogger<UpdateMarkSheetEntriesCommandHandler>.Instance);

        var updates = new List<MarksBulkUpdateItemDto>
        {
            new(student1Id, 95m, false, false, "Excellent work", entry1.Version),
            new(student2Id, 72m, false, false, "Good effort", entry2.Version)
        };

        var command = new UpdateMarkSheetEntriesCommand(markSheet.Id, updates);
        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.HasConflicts.Should().BeFalse();
        result.Value.UpdatedEntries.Should().HaveCount(2);
        result.Value.Conflicts.Should().BeEmpty();

        var updated1 = await db.MarkEntries.FirstAsync(e => e.StudentId == student1Id);
        updated1.MarksObtained.Should().Be(95m);
        updated1.Version.Should().Be(2);

        var updated2 = await db.MarkEntries.FirstAsync(e => e.StudentId == student2Id);
        updated2.MarksObtained.Should().Be(72m);
        updated2.Version.Should().Be(2);
    }

    [Fact]
    public async Task UpdateMarkSheetEntries_OutOfRange_ReturnsMarksOutOfRangeError()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var currentUser = new TestCurrentUser { TenantId = tenantId, Role = "Teacher" };
        var studentDirectory = new TestStudentDirectory();

        var examId = Guid.CreateVersion7();
        var subjectId = Guid.CreateVersion7();
        var classRoomId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();
        var studentId = Guid.CreateVersion7();

        var examSubject = ExamSubject.Create(tenantId, examId, subjectId, classRoomId, 100m, 33m);
        db.ExamSubjects.Add(examSubject);

        var markSheet = MarkSheet.Create(tenantId, examSubject.Id, sectionId);
        db.MarkSheets.Add(markSheet);

        var entry = MarkEntry.Create(tenantId, markSheet.Id, studentId);
        markSheet.AddEntry(entry);
        db.MarkEntries.Add(entry);
        await db.SaveChangesAsync();

        var handler = new UpdateMarkSheetEntriesCommandHandler(
            db,
            tenantContext,
            currentUser,
            studentDirectory,
            NullLogger<UpdateMarkSheetEntriesCommandHandler>.Instance);

        // Score 105 exceeds max marks 100
        var updates = new List<MarksBulkUpdateItemDto>
        {
            new(studentId, 105m, false, false, null, entry.Version)
        };

        var command = new UpdateMarkSheetEntriesCommand(markSheet.Id, updates);
        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MARKS_OUT_OF_RANGE");
    }

    [Fact]
    public async Task UpdateMarkSheetEntries_VersionMismatch_ReturnsMarksConflict()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var currentUser = new TestCurrentUser { TenantId = tenantId, Role = "Teacher" };
        var studentDirectory = new TestStudentDirectory();

        var examId = Guid.CreateVersion7();
        var subjectId = Guid.CreateVersion7();
        var classRoomId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();
        var studentId = Guid.CreateVersion7();

        var examSubject = ExamSubject.Create(tenantId, examId, subjectId, classRoomId, 100m, 33m);
        db.ExamSubjects.Add(examSubject);

        var markSheet = MarkSheet.Create(tenantId, examSubject.Id, sectionId);
        db.MarkSheets.Add(markSheet);

        var entry = MarkEntry.Create(tenantId, markSheet.Id, studentId);
        // Simulate existing version is 2
        entry.Update(80m, false, false, null, 1, currentUser.UserId ?? Guid.Empty);
        markSheet.AddEntry(entry);
        db.MarkEntries.Add(entry);
        await db.SaveChangesAsync();

        var handler = new UpdateMarkSheetEntriesCommandHandler(
            db,
            tenantContext,
            currentUser,
            studentDirectory,
            NullLogger<UpdateMarkSheetEntriesCommandHandler>.Instance);

        // Client submits with stale baseVersion = 1, while server is at 2
        var updates = new List<MarksBulkUpdateItemDto>
        {
            new(studentId, 85m, false, false, null, BaseVersion: 1)
        };

        var command = new UpdateMarkSheetEntriesCommand(markSheet.Id, updates);
        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.HasConflicts.Should().BeTrue();
        result.Value.Conflicts.Should().HaveCount(1);
        result.Value.Conflicts[0].CurrentVersion.Should().Be(2);
        result.Value.Conflicts[0].CurrentMarks.Should().Be(80m);
    }

    [Fact]
    public async Task SubmitMarkSheet_ValidDraft_TransitionsToSubmitted()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var currentUser = new TestCurrentUser { TenantId = tenantId, Role = "Teacher" };

        var examSubjectId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();

        var markSheet = MarkSheet.Create(tenantId, examSubjectId, sectionId);
        db.MarkSheets.Add(markSheet);
        await db.SaveChangesAsync();

        var handler = new SubmitMarkSheetCommandHandler(db, tenantContext, currentUser);
        var command = new SubmitMarkSheetCommand(markSheet.Id);

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be("Submitted");
        result.Value.SubmittedAt.Should().NotBeNull();
        result.Value.SubmittedByUserId.Should().Be(currentUser.UserId);

        var saved = await db.MarkSheets.FirstAsync(s => s.Id == markSheet.Id);
        saved.Status.Should().Be(MarkSheetStatus.Submitted);
    }

    [Fact]
    public async Task UpdateMarkSheet_WhenSubmitted_ReturnsMarksSheetNotDraft()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var currentUser = new TestCurrentUser { TenantId = tenantId, Role = "Teacher" };
        var studentDirectory = new TestStudentDirectory();

        var examId = Guid.CreateVersion7();
        var subjectId = Guid.CreateVersion7();
        var classRoomId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();
        var studentId = Guid.CreateVersion7();

        var examSubject = ExamSubject.Create(tenantId, examId, subjectId, classRoomId, 100m, 33m);
        db.ExamSubjects.Add(examSubject);

        var markSheet = MarkSheet.Create(tenantId, examSubject.Id, sectionId);
        markSheet.Submit(currentUser.UserId!.Value, DateTimeOffset.UtcNow);
        db.MarkSheets.Add(markSheet);

        var entry = MarkEntry.Create(tenantId, markSheet.Id, studentId);
        markSheet.AddEntry(entry);
        db.MarkEntries.Add(entry);
        await db.SaveChangesAsync();

        var handler = new UpdateMarkSheetEntriesCommandHandler(
            db,
            tenantContext,
            currentUser,
            studentDirectory,
            NullLogger<UpdateMarkSheetEntriesCommandHandler>.Instance);

        var updates = new List<MarksBulkUpdateItemDto>
        {
            new(studentId, 88m, false, false, null, entry.Version)
        };

        var command = new UpdateMarkSheetEntriesCommand(markSheet.Id, updates);
        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MARKS_SHEET_NOT_DRAFT");
    }

    [Fact]
    public async Task ReopenMarkSheet_WithShortReason_ReturnsReasonRequired()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var adminUser = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var outboxWriter = new TestOutboxWriter();

        var examSubjectId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();

        var markSheet = MarkSheet.Create(tenantId, examSubjectId, sectionId);
        markSheet.Submit(Guid.CreateVersion7(), DateTimeOffset.UtcNow);
        db.MarkSheets.Add(markSheet);
        await db.SaveChangesAsync();

        var handler = new ReopenMarkSheetCommandHandler(db, tenantContext, adminUser, outboxWriter);

        // Reason < 5 characters
        var command = new ReopenMarkSheetCommand(markSheet.Id, "oops");
        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("REASON_REQUIRED");
    }

    [Fact]
    public async Task ReopenMarkSheet_ValidReason_IncrementsVersionAndSavesHistory()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var adminUser = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var outboxWriter = new TestOutboxWriter();

        var examSubjectId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();
        var studentId = Guid.CreateVersion7();

        var markSheet = MarkSheet.Create(tenantId, examSubjectId, sectionId);
        markSheet.Submit(Guid.CreateVersion7(), DateTimeOffset.UtcNow);
        db.MarkSheets.Add(markSheet);

        var entry = MarkEntry.Create(tenantId, markSheet.Id, studentId);
        entry.Update(65m, false, false, "Initial", 1, Guid.CreateVersion7());
        markSheet.AddEntry(entry);
        db.MarkEntries.Add(entry);
        await db.SaveChangesAsync();

        var handler = new ReopenMarkSheetCommandHandler(db, tenantContext, adminUser, outboxWriter);

        var command = new ReopenMarkSheetCommand(markSheet.Id, "Teacher submitted marks before re-evaluation of roll 12.");
        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be("Draft");
        result.Value.Version.Should().Be(2);

        // MarkEntryVersion snapshot recorded
        var versions = await db.MarkEntryVersions.Where(v => v.MarkEntryId == entry.Id).ToListAsync();
        versions.Should().HaveCount(1);
        versions[0].MarksObtained.Should().Be(65m);
        versions[0].Reason.Should().Contain("re-evaluation");

        // Outbox event enqueued
        outboxWriter.EnqueuedEvents.Should().ContainSingle(e => e.Event is MarkSheetReopenedEvent);
    }

    [Fact]
    public async Task PublishMarkSheet_ApprovedSheet_EmitsMarksPublishedEvent()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var adminUser = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var outboxWriter = new TestOutboxWriter();

        var academicYearId = Guid.CreateVersion7();
        var subjectId = Guid.CreateVersion7();
        var classRoomId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();
        var studentId = Guid.CreateVersion7();

        var exam = Exam.Create(tenantId, academicYearId, null, "Mid Term", "MID",
            DateOnly.FromDateTime(DateTime.Today), DateOnly.FromDateTime(DateTime.Today.AddDays(7)));
        db.Exams.Add(exam);

        var examSubject = ExamSubject.Create(tenantId, exam.Id, subjectId, classRoomId, 100m, 33m);
        exam.AddSubject(examSubject);
        db.ExamSubjects.Add(examSubject);

        var markSheet = MarkSheet.Create(tenantId, examSubject.Id, sectionId);
        markSheet.Submit(Guid.CreateVersion7(), DateTimeOffset.UtcNow);
        markSheet.Approve(adminUser.UserId!.Value, DateTimeOffset.UtcNow);
        db.MarkSheets.Add(markSheet);

        var entry = MarkEntry.Create(tenantId, markSheet.Id, studentId);
        entry.Update(88m, false, false, "Well done", 1, adminUser.UserId.Value);
        markSheet.AddEntry(entry);
        db.MarkEntries.Add(entry);
        await db.SaveChangesAsync();

        var handler = new PublishMarkSheetCommandHandler(db, tenantContext, adminUser, outboxWriter);
        var command = new PublishMarkSheetCommand(markSheet.Id);

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be("Published");
        result.Value.PublishedAt.Should().NotBeNull();

        outboxWriter.EnqueuedEvents.Should().ContainSingle(e => e.Event is MarksPublishedEvent);
        var pubEvent = outboxWriter.EnqueuedEvents.First(e => e.Event is MarksPublishedEvent).Event as MarksPublishedEvent;
        pubEvent.Should().NotBeNull();
        pubEvent!.ExamId.Should().Be(exam.Id);
        pubEvent.SectionId.Should().Be(sectionId);
    }
}
