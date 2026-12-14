using System.IO.Compression;
using System.Text;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using School.Identity.Contracts;
using School.Records.Contracts;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;
using School.SharedKernel.Primitives;
using School.Tenancy.Application.Commands.Imports;
using School.Tenancy.Domain.Entities;
using School.Tenancy.Domain.Events;
using School.Tenancy.Infrastructure.Persistence;
using School.Tenancy.Infrastructure.Services;
using Xunit;

namespace School.Tenancy.Tests;

public class CsvImportValidationTests
{
    private static (TenancyDbContext db, Guid tenantId) CreateDbContext()
    {
        var tenantId = Guid.CreateVersion7();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var options = new DbContextOptionsBuilder<TenancyDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var db = new TenancyDbContext(options, tenantContext);
        return (db, tenantId);
    }

    [Fact]
    public async Task ParseAndValidate_ValidStudentCsv_ShouldProduceValidRecordsAndZeroErrors()
    {
        // Arrange
        var parser = new CsvImportParser(NullLogger<CsvImportParser>.Instance);
        var csv = """
                  AdmissionNumber,FirstName,LastName,DateOfBirth,Gender,Class,Section,GuardianMobile
                  ADM001,Aarav,Sharma,2015-05-12,Male,Class 1,A,+919876543210
                  ADM002,Ananya,Patel,2015-08-22,Female,Class 1,A,9876543211
                  ADM003,Vivaan,Gupta,2015-02-17,Male,Class 1,B,+919876543212
                  """;

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));

        // Act
        var result = await parser.ParseAndValidateAsync(
            stream,
            "Students",
            Guid.CreateVersion7(),
            Guid.CreateVersion7());

        // Assert
        result.TotalRows.Should().Be(3);
        result.Errors.Should().BeEmpty();
        result.ValidRecords.Should().HaveCount(3);
        result.ValidRecords[0].Data["FirstName"].Should().Be("Aarav");
        result.ValidRecords[1].Data["AdmissionNumber"].Should().Be("ADM002");
    }

    [Fact]
    public async Task ParseAndValidate_CorruptedRows_ShouldReportPerRowErrorsWithRowNumberAndColumn()
    {
        // Arrange
        var parser = new CsvImportParser(NullLogger<CsvImportParser>.Instance);
        var csv = """
                  AdmissionNumber,FirstName,LastName,DateOfBirth,Gender,Class,Section,GuardianMobile
                  ADM001,,Sharma,2015-05-12,Male,Class 1,A,+919876543210
                  ADM002,Ananya,Patel,invalid-date,Female,Class 1,A,12345
                  """;

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));

        // Act
        var result = await parser.ParseAndValidateAsync(
            stream,
            "Students",
            Guid.CreateVersion7(),
            Guid.CreateVersion7());

        // Assert
        result.TotalRows.Should().Be(2);
        result.Errors.Should().NotBeEmpty();

        // Row 2: Missing FirstName
        var row2Error = result.Errors.FirstOrDefault(e => e.RowNumber == 2 && e.ColumnName == "FirstName");
        row2Error.Should().NotBeNull();
        row2Error!.ErrorCode.Should().Be("MISSING_FIELD");

        // Row 3: Invalid Date & Invalid Phone
        var dateError = result.Errors.FirstOrDefault(e => e.RowNumber == 3 && e.ColumnName == "DateOfBirth");
        dateError.Should().NotBeNull();
        dateError!.ErrorCode.Should().Be("INVALID_DATE");

        var phoneError = result.Errors.FirstOrDefault(e => e.RowNumber == 3 && e.ColumnName == "GuardianMobile");
        phoneError.Should().NotBeNull();
        phoneError!.ErrorCode.Should().Be("INVALID_PHONE");
    }

    [Fact]
    public async Task ParseAndValidate_WithDuplicateAdmissionNumbers_ShouldProduceDuplicateError()
    {
        // Arrange
        var parser = new CsvImportParser(NullLogger<CsvImportParser>.Instance);
        var csv = """
                  AdmissionNumber,FirstName,LastName,DateOfBirth,Gender,Class,Section,GuardianMobile
                  ADM001,Aarav,Sharma,2015-05-12,Male,Class 1,A,+919876543210
                  ADM001,DuplicateAarav,Sharma,2015-05-12,Male,Class 1,A,+919876543211
                  """;

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));

        // Act
        var result = await parser.ParseAndValidateAsync(
            stream,
            "Students",
            Guid.CreateVersion7(),
            Guid.CreateVersion7());

        // Assert
        var dupError = result.Errors.FirstOrDefault(e => e.RowNumber == 3 && e.ColumnName == "AdmissionNumber");
        dupError.Should().NotBeNull();
        dupError!.ErrorCode.Should().Be("DUPLICATE_IN_FILE");
    }

    [Fact]
    public async Task ParseAndValidate_WithFormulaInjection_ShouldNeutralizeFormulas()
    {
        // Arrange
        var parser = new CsvImportParser(NullLogger<CsvImportParser>.Instance);
        var csv = """
                  AdmissionNumber,FirstName,LastName,DateOfBirth,Gender,Class,Section,GuardianMobile
                  =1+1,Aarav,=HYPERLINK("http://evil.com"),2015-05-12,Male,Class 1,A,+919876543210
                  """;

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));

        // Act
        var result = await parser.ParseAndValidateAsync(
            stream,
            "Students",
            Guid.CreateVersion7(),
            Guid.CreateVersion7());

        // Assert
        result.ValidRecords.Should().HaveCount(1);
        result.ValidRecords[0].Data["AdmissionNumber"].Should().StartWith("'=");
        result.ValidRecords[0].Data["LastName"].Should().StartWith("'=");
    }

    [Fact]
    public async Task CommitImport_WhenJobHasErrors_ShouldFailAndRejectCommit()
    {
        // Arrange
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);
        var outbox = new FakeOutboxWriter();

        var job = new ImportJob
        {
            TenantId = tenantId,
            Type = "Students",
            FileName = "students.csv",
            Status = "DryRunFailed",
            TotalRows = 10,
            ErrorRows = 2,
            SuccessRows = 8,
            IsDryRun = true
        };
        db.ImportJobs.Add(job);
        await db.SaveChangesAsync();

        var handler = new CommitImportCommandHandler(db, tenantContext, outbox, NullLogger<CommitImportCommandHandler>.Instance);

        // Act
        var result = await handler.HandleAsync(new CommitImportCommand(job.Id));

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("IMPORT_HAS_ERRORS");
        outbox.EnqueuedMessages.Should().BeEmpty();
    }

    [Fact]
    public async Task CommitImport_WhenDryRunCompletedWithZeroErrors_ShouldMarkCompletedAndEnqueueOutboxEvent()
    {
        // Arrange
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);
        var outbox = new FakeOutboxWriter();

        var job = new ImportJob
        {
            TenantId = tenantId,
            Type = "Students",
            FileName = "students.csv",
            Status = "DryRunCompleted",
            TotalRows = 100,
            ErrorRows = 0,
            SuccessRows = 100,
            IsDryRun = true
        };
        db.ImportJobs.Add(job);
        await db.SaveChangesAsync();

        var handler = new CommitImportCommandHandler(db, tenantContext, outbox, NullLogger<CommitImportCommandHandler>.Instance);

        // Act
        var result = await handler.HandleAsync(new CommitImportCommand(job.Id));

        // Assert
        result.IsSuccess.Should().BeTrue();
        job.Status.Should().Be("Completed");
        job.CompletedAt.Should().NotBeNull();
        outbox.EnqueuedMessages.Should().HaveCount(1);

        var domainEvent = outbox.EnqueuedMessages[0] as ImportJobCommittedDomainEvent;
        domainEvent.Should().NotBeNull();
        domainEvent!.TenantId.Should().Be(tenantId);
        domainEvent.ImportJobId.Should().Be(job.Id);
        domainEvent.TotalRows.Should().Be(100);
    }

    [Fact]
    public async Task UploadAndCommit_StudentsCsv_ShouldCreateClassSectionAndUpsertStudentsViaContract()
    {
        // Arrange
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);
        var outbox = new FakeOutboxWriter();
        var parser = new CsvImportParser(NullLogger<CsvImportParser>.Instance);
        var fakeRecordsImport = new FakeRecordsImportService();

        var csv = """
                  AdmissionNumber,FirstName,LastName,RollNumber,Class,Section,DateOfBirth,Gender,GuardianName,GuardianRelationship,GuardianMobile,Address
                  ADM-001,Aarav,Sharma,1,Class 10,A,2010-08-15,Male,Vikram Sharma,Father,+919876543210,Bokaro
                  """;

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var uploadHandler = new UploadImportFileCommandHandler(db, tenantContext, parser, NullLogger<UploadImportFileCommandHandler>.Instance);
        var uploadResult = await uploadHandler.HandleAsync(new UploadImportFileCommand("Students", "students.csv", stream, IsDryRun: true));
        uploadResult.IsSuccess.Should().BeTrue();

        var commitHandler = new CommitImportCommandHandler(db, tenantContext, outbox, NullLogger<CommitImportCommandHandler>.Instance, fakeRecordsImport);

        // Act
        var commitResult = await commitHandler.HandleAsync(new CommitImportCommand(uploadResult.Value.Id));

        // Assert
        commitResult.IsSuccess.Should().BeTrue();
        fakeRecordsImport.ImportedStudents.Should().HaveCount(1);
        fakeRecordsImport.ImportedStudents[0].AdmissionNumber.Should().Be("ADM-001");
        fakeRecordsImport.ImportedStudents[0].GuardianMobile.Should().Be("+919876543210");
        (await db.ClassRooms.CountAsync()).Should().Be(1);
        (await db.Sections.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Commit_WithTargetSchoolId_ProvisionsNewCredentials_AndSkipsExisting()
    {
        // Arrange: SuperAdmin has no TenantContext, passes TargetSchoolId
        var (db, targetSchoolId) = CreateDbContext();
        var unsetTenantContext = new TenantContext();
        var outbox = new FakeOutboxWriter();
        var parser = new CsvImportParser(NullLogger<CsvImportParser>.Instance);
        var fakeSystemScope = new FakeSystemScope();
        var fakeRecordsImport = new FakeRecordsImportService
        {
            GuardiansToReturn =
            [
                new ImportedGuardianInfo(Guid.NewGuid(), "Vikram Sharma", "+919876543210", null),
                new ImportedGuardianInfo(Guid.NewGuid(), "Existing Parent", "+919876543299", null),
            ]
        };
        var fakeProvisioning = new FakeUserProvisioningService(existingMobiles: ["+919876543299"]);

        var csv = """
                  AdmissionNumber,FirstName,LastName,RollNumber,Class,Section,DateOfBirth,Gender,GuardianName,GuardianRelationship,GuardianMobile,Address
                  ADM-001,Aarav,Sharma,1,Class 10,A,2010-08-15,Male,Vikram Sharma,Father,+919876543210,Bokaro
                  ADM-002,Riya,Verma,2,Class 10,A,2010-09-10,Female,Existing Parent,Mother,+919876543299,Bokaro
                  """;

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var uploadHandler = new UploadImportFileCommandHandler(
            db, unsetTenantContext, parser, NullLogger<UploadImportFileCommandHandler>.Instance,
            fakeRecordsImport, fakeSystemScope, fakeProvisioning);
        var uploadResult = await uploadHandler.HandleAsync(
            new UploadImportFileCommand("Students", "students.csv", stream, IsDryRun: true, TargetSchoolId: targetSchoolId));
        uploadResult.IsSuccess.Should().BeTrue();

        var commitHandler = new CommitImportCommandHandler(
            db, unsetTenantContext, outbox, NullLogger<CommitImportCommandHandler>.Instance,
            fakeRecordsImport, fakeSystemScope, fakeProvisioning);

        // Act
        var commitResult = await commitHandler.HandleAsync(
            new CommitImportCommand(uploadResult.Value.Id, TargetSchoolId: targetSchoolId));

        // Assert
        commitResult.IsSuccess.Should().BeTrue();
        commitResult.Value.ProvisionedCredentials.Should().HaveCount(1);
        commitResult.Value.ProvisionedCredentials[0].Identifier.Should().Be("+919876543210");
        commitResult.Value.ProvisionedCredentials[0].Role.Should().Be("Parent");
        commitResult.Value.ProvisionedCredentials[0].TemporarySecret.Should().Be("654321");
        fakeSystemScope.BeginCount.Should().BeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public async Task ParseAndValidate_StaffCsvWithQuotedBomAndZeroWidthChars_ShouldRecognizeEmployeeCodeHeader()
    {
        var parser = new CsvImportParser(NullLogger<CsvImportParser>.Instance);
        var csv = "\"\uFEFF\u200BEmployeeCode\",FirstName,LastName,Email,Mobile,Role,Designation\r\n" +
                  "EMP-001,Sunita,Sharma,sunita.sharma@school.edu.in,+919876540002,Teacher,Senior Class Teacher\r\n";

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));

        var result = await parser.ParseAndValidateAsync(
            stream,
            "Staff",
            Guid.CreateVersion7(),
            Guid.CreateVersion7());

        result.Errors.Should().BeEmpty();
        result.ValidRecords.Should().HaveCount(1);
        result.ValidRecords[0].Data["EmployeeCode"].Should().Be("EMP-001");
    }

    [Fact]
    public async Task ParseAndValidate_StaffCsvWithSemicolonDelimiter_ShouldParseHeadersAndRows()
    {
        var parser = new CsvImportParser(NullLogger<CsvImportParser>.Instance);
        var csv = "EmployeeCode;FirstName;LastName;Email;Mobile;Role;Designation\r\n" +
                  "EMP-002;Rajesh;Verma;rajesh.verma@school.edu.in;9876540003;Principal;School Principal\r\n";

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));

        var result = await parser.ParseAndValidateAsync(
            stream,
            "Staff",
            Guid.CreateVersion7(),
            Guid.CreateVersion7());

        result.Errors.Should().BeEmpty();
        result.ValidRecords.Should().HaveCount(1);
        result.ValidRecords[0].Data["EmployeeCode"].Should().Be("EMP-002");
    }

    [Fact]
    public async Task ParseAndValidate_StaffXlsxWorkbook_ShouldReadStaffSheetAndRecognizeEmployeeCodeHeader()
    {
        var parser = new CsvImportParser(NullLogger<CsvImportParser>.Instance);
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteZipEntry(archive, "xl/workbook.xml",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"
                          xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
                  <sheets>
                    <sheet name="Instructions" sheetId="1" r:id="rId1"/>
                    <sheet name="Staff" sheetId="2" r:id="rId2"/>
                  </sheets>
                </workbook>
                """);
            WriteZipEntry(archive, "xl/_rels/workbook.xml.rels",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
                  <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet2.xml"/>
                </Relationships>
                """);
            WriteZipEntry(archive, "xl/sharedStrings.xml",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <sst xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" count="2" uniqueCount="2">
                  <si><t>EmployeeCode</t></si>
                  <si><t>EMP-003</t></si>
                </sst>
                """);
            WriteZipEntry(archive, "xl/worksheets/sheet1.xml",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
                  <sheetData>
                    <row r="1"><c r="A1" t="inlineStr"><is><t>Instructions</t></is></c></row>
                  </sheetData>
                </worksheet>
                """);
            WriteZipEntry(archive, "xl/worksheets/sheet2.xml",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
                  <sheetData>
                    <row r="1">
                      <c r="A1" t="s"><v>0</v></c>
                      <c r="B1" t="inlineStr"><is><t>FirstName</t></is></c>
                      <c r="C1" t="inlineStr"><is><t>LastName</t></is></c>
                      <c r="D1" t="inlineStr"><is><t>Email</t></is></c>
                      <c r="E1" t="inlineStr"><is><t>Mobile</t></is></c>
                    </row>
                    <row r="2">
                      <c r="A2" t="s"><v>1</v></c>
                      <c r="B2" t="inlineStr"><is><t>Anita</t></is></c>
                      <c r="C2" t="inlineStr"><is><t>Kapoor</t></is></c>
                      <c r="D2" t="inlineStr"><is><t>anita.kapoor@school.edu.in</t></is></c>
                      <c r="E2" t="inlineStr"><is><t>+919876540004</t></is></c>
                    </row>
                  </sheetData>
                </worksheet>
                """);
        }

        stream.Position = 0;

        var result = await parser.ParseAndValidateAsync(
            stream,
            "Staff",
            Guid.CreateVersion7(),
            Guid.CreateVersion7());

        result.Errors.Should().BeEmpty();
        result.ValidRecords.Should().HaveCount(1);
        result.ValidRecords[0].Data["EmployeeCode"].Should().Be("EMP-003");
        result.ValidRecords[0].Data["FirstName"].Should().Be("Anita");
    }

    [Fact]
    public async Task ParseAndValidate_CorruptZipStream_ShouldReturnInvalidFileError()
    {
        var parser = new CsvImportParser(NullLogger<CsvImportParser>.Instance);
        using var stream = new MemoryStream([0x50, 0x4B, 0x03, 0x04, 0x00, 0x01, 0x02]);

        var result = await parser.ParseAndValidateAsync(
            stream,
            "Staff",
            Guid.CreateVersion7(),
            Guid.CreateVersion7());

        result.Errors.Should().ContainSingle(e => e.ErrorCode == "INVALID_FILE");
    }

    private static void WriteZipEntry(ZipArchive archive, string entryName, string content)
    {
        var entry = archive.CreateEntry(entryName);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        writer.Write(content);
    }

    private sealed class FakeSystemScope : ISystemScope
    {
        public bool IsActive { get; private set; }
        public string Reason { get; private set; } = string.Empty;
        public int BeginCount { get; private set; }

        public IDisposable Begin(string reason)
        {
            IsActive = true;
            Reason = reason;
            BeginCount++;
            return this;
        }

        public void Dispose() => IsActive = false;
    }

    private sealed class FakeUserProvisioningService(IEnumerable<string>? existingMobiles = null) : IUserProvisioningService
    {
        private readonly HashSet<string> _existingMobiles = new(existingMobiles ?? [], StringComparer.OrdinalIgnoreCase);

        public Task<Result<ProvisionedPrincipalDto>> ProvisionSchoolPrincipalAsync(Guid tenantId, string email, string mobile, string? temporaryPassword = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Result<ProvisionedPrincipalDto>> ResetSchoolPrincipalPasswordAsync(Guid tenantId, string? temporaryPassword = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Result<ProvisionStaffAccountResult>> ProvisionOrResetStaffAsync(ProvisionStaffAccountRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(Result<ProvisionStaffAccountResult>.Success(
                new ProvisionStaffAccountResult(Guid.NewGuid(), Guid.NewGuid(), request.Email, "TempPass123!", true, false)));

        public Task<IReadOnlyList<Result<ProvisionStaffAccountResult>>> ProvisionOrResetStaffBatchAsync(
            IReadOnlyList<ProvisionStaffAccountRequest> requests,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Result<ProvisionStaffAccountResult>> results = requests
                .Select(r => Result<ProvisionStaffAccountResult>.Success(
                    new ProvisionStaffAccountResult(Guid.NewGuid(), Guid.NewGuid(), r.Email, "TempPass123!", true, false)))
                .ToList();
            return Task.FromResult(results);
        }

        public Task<Result<ProvisionParentAccountResult>> ProvisionOrResetParentAsync(ProvisionParentAccountRequest request, CancellationToken cancellationToken = default)
        {
            var isExisting = _existingMobiles.Contains(request.Mobile);
            return Task.FromResult(Result<ProvisionParentAccountResult>.Success(
                new ProvisionParentAccountResult(Guid.NewGuid(), Guid.NewGuid(), request.Mobile, isExisting ? null : "654321", true, isExisting)));
        }

        public Task<IReadOnlyList<Result<ProvisionParentAccountResult>>> ProvisionOrResetParentsBatchAsync(
            IReadOnlyList<ProvisionParentAccountRequest> requests,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Result<ProvisionParentAccountResult>> results = requests
                .Select(r =>
                {
                    var isExisting = _existingMobiles.Contains(r.Mobile);
                    return Result<ProvisionParentAccountResult>.Success(
                        new ProvisionParentAccountResult(Guid.NewGuid(), Guid.NewGuid(), r.Mobile, isExisting ? null : "654321", true, isExisting));
                })
                .ToList();
            return Task.FromResult(results);
        }

        public Task SuspendStaffMembershipAsync(Guid tenantId, Guid staffId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class FakeRecordsImportService : IRecordsImportService
    {
        public List<StudentImportRowDto> ImportedStudents { get; } = [];
        public List<StaffImportRowDto> ImportedStaff { get; } = [];
        public List<GuardianImportRowDto> ImportedGuardians { get; } = [];
        public List<ImportedGuardianInfo>? GuardiansToReturn { get; init; }

        public Task<ImportApplyResultDto> ImportStudentsAsync(Guid tenantId, IReadOnlyList<StudentImportRowDto> rows, CancellationToken cancellationToken = default)
        {
            ImportedStudents.AddRange(rows);
            return Task.FromResult(new ImportApplyResultDto(rows.Count, 0, Guardians: GuardiansToReturn));
        }

        public Task<ImportApplyResultDto> ImportStaffAsync(Guid tenantId, IReadOnlyList<StaffImportRowDto> rows, CancellationToken cancellationToken = default)
        {
            ImportedStaff.AddRange(rows);
            return Task.FromResult(new ImportApplyResultDto(rows.Count, 0));
        }

        public Task<ImportApplyResultDto> ImportGuardiansAsync(Guid tenantId, IReadOnlyList<GuardianImportRowDto> rows, CancellationToken cancellationToken = default)
        {
            ImportedGuardians.AddRange(rows);
            return Task.FromResult(new ImportApplyResultDto(rows.Count, 0));
        }
    }

    private sealed class FakeOutboxWriter : IOutboxWriter
    {
        public List<object> EnqueuedMessages { get; } = [];

        public Task EnqueueAsync<TEvent>(TEvent domainEvent, Guid? tenantId = null, string queue = "default", CancellationToken cancellationToken = default) where TEvent : class
        {
            EnqueuedMessages.Add(domainEvent);
            return Task.CompletedTask;
        }

        public Task EnqueueMessageAsync(OutboxMessage message, CancellationToken cancellationToken = default)
        {
            EnqueuedMessages.Add(message);
            return Task.CompletedTask;
        }
    }
}
