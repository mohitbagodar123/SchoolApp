using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using School.Academics.Domain.Entities;
using School.Academics.Domain.Enums;
using School.Academics.Infrastructure.Persistence;
using School.Fees.Domain.Entities;
using School.Fees.Domain.Enums;
using School.Fees.Infrastructure.Persistence;
using School.Identity.Application.Common;
using School.Identity.Domain.Entities;
using School.Identity.Infrastructure.Persistence;
using School.Records.Domain.Entities;
using School.Records.Infrastructure.Persistence;
using School.SharedKernel.MultiTenancy;
using School.Tenancy.Domain.Entities;
using School.Tenancy.Infrastructure.Persistence;

namespace School.Host.Api.Seeding;

public static class DemoDataSeeder
{
    public static async Task<object> SeedAsync(IServiceProvider sp)
    {
        using var scope = sp.CreateScope();
        var tenantId = Guid.Parse("01918342-1234-7000-8000-000000000001");
        var tenantContext = scope.ServiceProvider.GetRequiredService<TenantContext>();
        tenantContext.SetTenantId(tenantId);

        var identityDb = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var tenancyDb = scope.ServiceProvider.GetRequiredService<TenancyDbContext>();
        var recordsDb = scope.ServiceProvider.GetRequiredService<RecordsDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        // 1. Tenant: Delhi Public School
        var school = await tenancyDb.Schools.FirstOrDefaultAsync(s => s.Id == tenantId);
        if (school == null)
        {
            school = new School.Tenancy.Domain.Entities.School
            {
                Id = tenantId,
                Name = "Delhi Public School, Sector 4",
                Code = "DPS001",
                Board = "CBSE",
                TimeZone = "Asia/Kolkata",
                MaxStudents = 5000,
                ContactEmail = "principal@dpsbokaro.com",
                ContactMobile = "+919876540001",
                Status = "Active",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            tenancyDb.Schools.Add(school);
            await tenancyDb.SaveChangesAsync();
        }

        // 2. Academic Year, Classes, Sections, and Subjects
        var academicYearId = Guid.Parse("01918342-1234-7000-8000-000000000002");
        var acadYear = await tenancyDb.AcademicYears.FirstOrDefaultAsync(y => y.Id == academicYearId);
        if (acadYear == null)
        {
            acadYear = new AcademicYear
            {
                Id = academicYearId,
                TenantId = tenantId,
                Name = "2026-2027",
                StartDate = new DateOnly(2026, 4, 1),
                EndDate = new DateOnly(2027, 3, 31),
                IsCurrent = true,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            tenancyDb.AcademicYears.Add(acadYear);
            await tenancyDb.SaveChangesAsync();
        }

        var classRoomId = Guid.Parse("01918342-1234-7000-8000-000000000003");
        var classRoom = await tenancyDb.ClassRooms.FirstOrDefaultAsync(c => c.Id == classRoomId);
        if (classRoom == null)
        {
            classRoom = new ClassRoom
            {
                Id = classRoomId,
                TenantId = tenantId,
                Name = "Class 10",
                DisplayOrder = 10,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            tenancyDb.ClassRooms.Add(classRoom);
            await tenancyDb.SaveChangesAsync();
        }

        var sectionId = Guid.Parse("01918342-1234-7000-8000-000000000004");
        var section = await tenancyDb.Sections.FirstOrDefaultAsync(s => s.Id == sectionId);
        if (section == null)
        {
            section = new Section
            {
                Id = sectionId,
                TenantId = tenantId,
                ClassRoomId = classRoomId,
                Name = "A",
                RoomNumber = "Room 101",
                Capacity = 40,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            tenancyDb.Sections.Add(section);
            await tenancyDb.SaveChangesAsync();
        }

        var section10BId = Guid.Parse("01918342-1234-7000-8000-000000000005");
        if (!await tenancyDb.Sections.AnyAsync(s => s.Id == section10BId))
        {
            tenancyDb.Sections.Add(new Section
            {
                Id = section10BId,
                TenantId = tenantId,
                ClassRoomId = classRoomId,
                Name = "B",
                RoomNumber = "Room 102",
                Capacity = 40,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });
            await tenancyDb.SaveChangesAsync();
        }

        var class9Id = Guid.Parse("01918342-1234-7000-8000-000000000006");
        var class9 = await tenancyDb.ClassRooms.FirstOrDefaultAsync(c => c.Id == class9Id);
        if (class9 == null)
        {
            class9 = new ClassRoom
            {
                Id = class9Id,
                TenantId = tenantId,
                Name = "Class 9",
                DisplayOrder = 9,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            tenancyDb.ClassRooms.Add(class9);
            await tenancyDb.SaveChangesAsync();
        }

        var section9AId = Guid.Parse("01918342-1234-7000-8000-000000000007");
        if (!await tenancyDb.Sections.AnyAsync(s => s.Id == section9AId))
        {
            tenancyDb.Sections.Add(new Section
            {
                Id = section9AId,
                TenantId = tenantId,
                ClassRoomId = class9Id,
                Name = "A",
                RoomNumber = "Room 201",
                Capacity = 40,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });
            await tenancyDb.SaveChangesAsync();
        }

        // Subjects
        var subMathId = Guid.Parse("01918342-1234-7000-8000-000000000101");
        var subSciId = Guid.Parse("01918342-1234-7000-8000-000000000102");
        var subEngId = Guid.Parse("01918342-1234-7000-8000-000000000103");
        var subHinId = Guid.Parse("01918342-1234-7000-8000-000000000104");
        var subSstId = Guid.Parse("01918342-1234-7000-8000-000000000105");

        var subjectsToSeed = new (Guid Id, string Name, string Code, bool IsElective)[]
        {
            (subMathId, "Mathematics", "041", false),
            (subSciId, "Science", "086", false),
            (subEngId, "English Language & Literature", "184", false),
            (subHinId, "Hindi Course-A", "002", false),
            (subSstId, "Social Science", "087", false),
        };

        foreach (var sub in subjectsToSeed)
        {
            if (!await tenancyDb.Subjects.AnyAsync(s => s.Id == sub.Id))
            {
                tenancyDb.Subjects.Add(new Subject
                {
                    Id = sub.Id,
                    TenantId = tenantId,
                    Name = sub.Name,
                    Code = sub.Code,
                    IsElective = sub.IsElective,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                });
            }
        }
        await tenancyDb.SaveChangesAsync();

        // 3. SchoolAdmin User
        var adminEmail = "principal@dpsbokaro.com";
        var adminUser = await identityDb.Users.FirstOrDefaultAsync(u => u.Email == adminEmail);
        if (adminUser == null)
        {
            adminUser = new User
            {
                Id = Guid.Parse("01918342-1234-7000-8000-000000000010"),
                Email = adminEmail,
                Mobile = "9876540001",
                PasswordHash = passwordHasher.HashPassword("Vidyalaya@2026"),
                IsSuperAdmin = false,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            identityDb.Users.Add(adminUser);
            identityDb.Memberships.Add(new Membership
            {
                Id = Guid.CreateVersion7(),
                UserId = adminUser.Id,
                TenantId = tenantId,
                Role = MembershipRoles.SchoolAdmin,
                Status = MembershipStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });
            await identityDb.SaveChangesAsync();
        }

        // 4. Teacher User
        var teacherEmail = "sunita.sharma@dpsbokaro.com";
        var teacherUser = await identityDb.Users.FirstOrDefaultAsync(u => u.Email == teacherEmail);
        if (teacherUser == null)
        {
            teacherUser = new User
            {
                Id = Guid.Parse("01918342-1234-7000-8000-000000000020"),
                Email = teacherEmail,
                Mobile = "+919876540002",
                PasswordHash = passwordHasher.HashPassword("Teacher@2026"),
                IsSuperAdmin = false,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            identityDb.Users.Add(teacherUser);
            identityDb.Memberships.Add(new Membership
            {
                Id = Guid.CreateVersion7(),
                UserId = teacherUser.Id,
                TenantId = tenantId,
                Role = MembershipRoles.Teacher,
                Status = MembershipStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });
            await identityDb.SaveChangesAsync();
        }

        // 5. Parent User
        var parentMobile = "+919876543210";
        var parentUser = await identityDb.Users.FirstOrDefaultAsync(u => u.Mobile == parentMobile || u.Mobile == "9876543210");
        if (parentUser == null)
        {
            parentUser = new User
            {
                Id = Guid.Parse("01918342-1234-7000-8000-000000000030"),
                Mobile = parentMobile,
                Email = "vikram.sharma@example.com",
                PasswordHash = passwordHasher.HashPassword("123456"),
                IsSuperAdmin = false,
                MustChangePassword = false,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            identityDb.Users.Add(parentUser);
            identityDb.Memberships.Add(new Membership
            {
                Id = Guid.CreateVersion7(),
                UserId = parentUser.Id,
                TenantId = tenantId,
                Role = MembershipRoles.Parent,
                Status = MembershipStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });
            await identityDb.SaveChangesAsync();
        }
        else if (string.IsNullOrEmpty(parentUser.PasswordHash))
        {
            parentUser.PasswordHash = passwordHasher.HashPassword("123456");
            parentUser.UpdatedAt = DateTimeOffset.UtcNow;
            await identityDb.SaveChangesAsync();
        }

        // 6. Records Module: Students & Guardians
        var studentId = Guid.Parse("01918342-1234-7000-8000-000000000040");
        var student = await recordsDb.Students.FirstOrDefaultAsync(s => s.Id == studentId);
        if (student == null)
        {
            student = new Student
            {
                Id = studentId,
                TenantId = tenantId,
                AdmissionNumber = "ADM-2026-001",
                FirstName = "Aarav",
                LastName = "Sharma",
                RollNumber = "1",
                CurrentClassRoomId = classRoomId,
                CurrentSectionId = sectionId,
                DateOfBirth = new DateOnly(2010, 8, 15),
                Gender = "Male",
                Address = "Sector 4, Bokaro Steel City 827004",
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            recordsDb.Students.Add(student);

            var guardian = new Guardian
            {
                Id = Guid.Parse("01918342-1234-7000-8000-000000000050"),
                TenantId = tenantId,
                Mobile = parentMobile,
                FirstName = "Vikram",
                LastName = "Sharma",
                Address = "Sector 4, Bokaro Steel City 827004",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            recordsDb.Guardians.Add(guardian);

            recordsDb.GuardianStudentLinks.Add(new GuardianStudentLink
            {
                Id = Guid.CreateVersion7(),
                TenantId = tenantId,
                GuardianId = guardian.Id,
                StudentId = student.Id,
                Relationship = "Father",
                IsPrimaryContact = true,
                CanPickUp = true,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });
            await recordsDb.SaveChangesAsync();
        }

        var student2Id = Guid.Parse("01918342-1234-7000-8000-000000000041");
        var student2 = await recordsDb.Students.FirstOrDefaultAsync(s => s.Id == student2Id);
        if (student2 == null)
        {
            student2 = new Student
            {
                Id = student2Id,
                TenantId = tenantId,
                AdmissionNumber = "ADM-2026-002",
                FirstName = "Priya",
                LastName = "Patel",
                RollNumber = "2",
                CurrentClassRoomId = classRoomId,
                CurrentSectionId = sectionId,
                DateOfBirth = new DateOnly(2010, 5, 20),
                Gender = "Female",
                Address = "Sector 4, Bokaro Steel City 827004",
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            recordsDb.Students.Add(student2);
        }

        var student3Id = Guid.Parse("01918342-1234-7000-8000-000000000042");
        var student3 = await recordsDb.Students.FirstOrDefaultAsync(s => s.Id == student3Id);
        if (student3 == null)
        {
            student3 = new Student
            {
                Id = student3Id,
                TenantId = tenantId,
                AdmissionNumber = "ADM-2026-003",
                FirstName = "Rohan",
                LastName = "Verma",
                RollNumber = "3",
                CurrentClassRoomId = classRoomId,
                CurrentSectionId = sectionId,
                DateOfBirth = new DateOnly(2010, 11, 10),
                Gender = "Male",
                Address = "Sector 4, Bokaro Steel City 827004",
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            recordsDb.Students.Add(student3);
        }

        var student4Id = Guid.Parse("01918342-1234-7000-8000-000000000043");
        var student4 = await recordsDb.Students.FirstOrDefaultAsync(s => s.Id == student4Id || s.AdmissionNumber == "ADM-2026-015");
        if (student4 == null)
        {
            student4 = new Student
            {
                Id = student4Id,
                TenantId = tenantId,
                AdmissionNumber = "ADM-2026-015",
                FirstName = "Ananya",
                LastName = "Singh",
                RollNumber = "1",
                CurrentClassRoomId = class9Id,
                CurrentSectionId = section9AId,
                DateOfBirth = new DateOnly(2011, 3, 25),
                Gender = "Female",
                Address = "Sector 5, Bokaro Steel City 827005",
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            recordsDb.Students.Add(student4);
        }
        await recordsDb.SaveChangesAsync();

        var demoGuardianId = Guid.Parse("01918342-1234-7000-8000-000000000050");
        var hasSecondChildLink = await recordsDb.GuardianStudentLinks
            .AnyAsync(l => l.GuardianId == demoGuardianId && l.StudentId == student4.Id);
        if (!hasSecondChildLink)
        {
            var demoGuardianExists = await recordsDb.Guardians.AnyAsync(g => g.Id == demoGuardianId);
            if (demoGuardianExists)
            {
                recordsDb.GuardianStudentLinks.Add(new GuardianStudentLink
                {
                    Id = Guid.CreateVersion7(),
                    TenantId = tenantId,
                    GuardianId = demoGuardianId,
                    StudentId = student4.Id,
                    Relationship = "Guardian",
                    IsPrimaryContact = true,
                    CanPickUp = true,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                });
                await recordsDb.SaveChangesAsync();
            }
        }

        // 6b. Records Module: Staff & Teaching Assignments
        var staff1Id = Guid.Parse("01918342-1234-7000-8000-000000000060");
        var staff1 = await recordsDb.Staff.FirstOrDefaultAsync(s => s.Id == staff1Id);
        if (staff1 == null)
        {
            staff1 = new Staff
            {
                Id = staff1Id,
                TenantId = tenantId,
                EmployeeCode = "EMP001",
                FirstName = "Sunita",
                LastName = "Sharma",
                Email = teacherEmail,
                Mobile = "9876540002",
                Role = "Teacher",
                Designation = "PGT Mathematics & Class Teacher",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            recordsDb.Staff.Add(staff1);

            var staff2 = new Staff
            {
                Id = Guid.Parse("01918342-1234-7000-8000-000000000061"),
                TenantId = tenantId,
                EmployeeCode = "EMP002",
                FirstName = "Rajesh",
                LastName = "Kumar",
                Email = "rajesh.kumar@dpsbokaro.com",
                Mobile = "9876540003",
                Role = "Teacher",
                Designation = "TGT Science",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            recordsDb.Staff.Add(staff2);

            var staff3 = new Staff
            {
                Id = Guid.Parse("01918342-1234-7000-8000-000000000062"),
                TenantId = tenantId,
                EmployeeCode = "EMP003",
                FirstName = "Anita",
                LastName = "Deshmukh",
                Email = "anita.deshmukh@dpsbokaro.com",
                Mobile = "9876540004",
                Role = "Teacher",
                Designation = "TGT English Literature",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            recordsDb.Staff.Add(staff3);

            // Teaching Assignments
            recordsDb.TeachingAssignments.AddRange(
                new TeachingAssignment
                {
                    Id = Guid.CreateVersion7(),
                    TenantId = tenantId,
                    StaffId = staff1.Id,
                    SectionId = sectionId,
                    SubjectId = subMathId,
                    IsClassTeacher = true,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                },
                new TeachingAssignment
                {
                    Id = Guid.CreateVersion7(),
                    TenantId = tenantId,
                    StaffId = staff2.Id,
                    SectionId = sectionId,
                    SubjectId = subSciId,
                    IsClassTeacher = false,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                },
                new TeachingAssignment
                {
                    Id = Guid.CreateVersion7(),
                    TenantId = tenantId,
                    StaffId = staff2.Id,
                    SectionId = section9AId,
                    SubjectId = subSciId,
                    IsClassTeacher = true,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                },
                new TeachingAssignment
                {
                    Id = Guid.CreateVersion7(),
                    TenantId = tenantId,
                    StaffId = staff3.Id,
                    SectionId = sectionId,
                    SubjectId = subEngId,
                    IsClassTeacher = false,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                }
            );

            await recordsDb.SaveChangesAsync();
        }

        // 6b. Seed Demo Portrait Images for Students & Staff
        var config = scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();
        var uploadsRoot = config["Storage:LocalUploadsPath"] ?? Path.Combine(AppContext.BaseDirectory, "uploads");
        DemoAvatarGenerator.EnsureDemoAvatars(uploadsRoot);

        var demoStudents = await recordsDb.Students
            .Where(s => s.TenantId == tenantId && s.DeletedAt == null && string.IsNullOrEmpty(s.PhotoUrl))
            .OrderBy(s => s.AdmissionNumber)
            .ToListAsync();
        for (int i = 0; i < demoStudents.Count; i++)
        {
            demoStudents[i].PhotoUrl = $"/api/v1/records/photos/demo/kid_{(i % 4) + 1}.png";
        }

        var demoStaff = await recordsDb.Staff
            .Where(s => s.TenantId == tenantId && s.DeletedAt == null && string.IsNullOrEmpty(s.PhotoUrl))
            .OrderBy(s => s.EmployeeCode)
            .ToListAsync();
        for (int i = 0; i < demoStaff.Count; i++)
        {
            demoStaff[i].PhotoUrl = $"/api/v1/records/photos/demo/staff_{(i % 3) + 1}.png";
        }

        if (demoStudents.Count > 0 || demoStaff.Count > 0)
        {
            await recordsDb.SaveChangesAsync();
        }

        // 7. Fees Module
        var feesDb = scope.ServiceProvider.GetRequiredService<FeesDbContext>();
        var monthTerm = "April 2026";
        var sampleInvNo = "INV-2026-04-001";
        var existingInv = await feesDb.FeeInvoices.FirstOrDefaultAsync(i => i.InvoiceNumber == sampleInvNo);
        if (existingInv == null)
        {
            var feeStructure = FeeStructure.Create(
                tenantId,
                academicYearId,
                classRoomId,
                "Class 10",
                monthTerm,
                DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
                "dpsbokaro@sbi",
                [
                    ("Tuition Fee", FeeHeadCategory.Tuition, 3500m, true),
                    ("Computer Lab Fee", FeeHeadCategory.Lab, 600m, true),
                    ("Activity & Sports Fee", FeeHeadCategory.Activity, 400m, true)
                ]);
            feesDb.FeeStructures.Add(feeStructure);

            var inv1 = FeeInvoice.Create(
                tenantId,
                feeStructure.Id,
                studentId,
                "Aarav Sharma",
                "ADM-2026-001",
                "Class 10-A",
                sampleInvNo,
                feeStructure.TermName,
                feeStructure.DueDate,
                feeStructure.UpiVpa,
                feeStructure.Items.Select(x => (x.HeadName, x.Category, x.Amount)));
            feesDb.FeeInvoices.Add(inv1);

            var inv2 = FeeInvoice.Create(
                tenantId,
                feeStructure.Id,
                student2Id,
                "Priya Patel",
                "ADM-2026-002",
                "Class 10-A",
                "INV-2026-04-002",
                feeStructure.TermName,
                feeStructure.DueDate,
                feeStructure.UpiVpa,
                feeStructure.Items.Select(x => (x.HeadName, x.Category, x.Amount)));
            inv2.RecordOfflinePayment(4500m, PaymentMethod.Cash, "RCP/2026/00042", "HASH-DEMO-02", adminUser.Id, "CASH-REC", "Paid in full at counter", DateTimeOffset.UtcNow);
            feesDb.FeeInvoices.Add(inv2);

            var inv3 = FeeInvoice.Create(
                tenantId,
                feeStructure.Id,
                student3Id,
                "Rohan Verma",
                "ADM-2026-003",
                "Class 10-A",
                "INV-2026-04-003",
                feeStructure.TermName,
                feeStructure.DueDate,
                feeStructure.UpiVpa,
                feeStructure.Items.Select(x => (x.HeadName, x.Category, x.Amount)));
            inv3.RecordOfflinePayment(2000m, PaymentMethod.UpiIntent, "RCP/2026/00043", "HASH-DEMO-03", adminUser.Id, "UPI-PARTIAL-01", "Partial payment via UPI", DateTimeOffset.UtcNow);
            feesDb.FeeInvoices.Add(inv3);

            var feeStructureClass9 = FeeStructure.Create(
                tenantId,
                academicYearId,
                class9Id,
                "Class 9",
                monthTerm,
                DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
                "dpsbokaro@sbi",
                [
                    ("Tuition Fee", FeeHeadCategory.Tuition, 3200m, true),
                    ("Computer Lab Fee", FeeHeadCategory.Lab, 600m, true),
                    ("Activity & Sports Fee", FeeHeadCategory.Activity, 400m, true)
                ]);
            feesDb.FeeStructures.Add(feeStructureClass9);

            var inv4 = FeeInvoice.Create(
                tenantId,
                feeStructureClass9.Id,
                student4Id,
                "Ananya Singh",
                "ADM-2026-015",
                "Class 9-A",
                "INV-2026-04-015",
                feeStructureClass9.TermName,
                feeStructureClass9.DueDate,
                feeStructureClass9.UpiVpa,
                feeStructureClass9.Items.Select(x => (x.HeadName, x.Category, x.Amount)));
            feesDb.FeeInvoices.Add(inv4);

            await feesDb.SaveChangesAsync();
        }

        // 8. Academics Module
        var academicsDb = scope.ServiceProvider.GetRequiredService<AcademicsDbContext>();

        var defaultScale = await academicsDb.GradeScales.FirstOrDefaultAsync(g => g.TenantId == tenantId && g.IsDefault);
        if (defaultScale == null)
        {
            defaultScale = GradeScale.Create(tenantId, "CBSE 9-Point Scale", GradeScaleType.Letter, true);
            academicsDb.GradeScales.Add(defaultScale);
            await academicsDb.SaveChangesAsync();
        }

        var examPt1Id = Guid.Parse("01918342-1234-7000-8000-000000000201");
        var examPt1 = await academicsDb.Exams.Include(e => e.Subjects).FirstOrDefaultAsync(e => e.Id == examPt1Id);
        if (examPt1 == null)
        {
            examPt1 = Exam.Create(
                tenantId,
                academicYearId,
                null,
                "Periodic Test 1 (PT-1)",
                "PT-1",
                new DateOnly(2026, 7, 10),
                new DateOnly(2026, 7, 20));
            examPt1.Schedule();

            var esMath10 = ExamSubject.Create(tenantId, examPt1.Id, subMathId, classRoomId, 100m, 33m, 100m, 1);
            var esSci10 = ExamSubject.Create(tenantId, examPt1.Id, subSciId, classRoomId, 100m, 33m, 100m, 2);
            var esEng10 = ExamSubject.Create(tenantId, examPt1.Id, subEngId, classRoomId, 100m, 33m, 100m, 3);
            var esHin10 = ExamSubject.Create(tenantId, examPt1.Id, subHinId, classRoomId, 100m, 33m, 100m, 4);
            var esSst10 = ExamSubject.Create(tenantId, examPt1.Id, subSstId, classRoomId, 100m, 33m, 100m, 5);

            var esMath9 = ExamSubject.Create(tenantId, examPt1.Id, subMathId, class9Id, 100m, 33m, 100m, 1);
            var esSci9 = ExamSubject.Create(tenantId, examPt1.Id, subSciId, class9Id, 100m, 33m, 100m, 2);

            examPt1.AddSubject(esMath10);
            examPt1.AddSubject(esSci10);
            examPt1.AddSubject(esEng10);
            examPt1.AddSubject(esHin10);
            examPt1.AddSubject(esSst10);
            examPt1.AddSubject(esMath9);
            examPt1.AddSubject(esSci9);

            academicsDb.Exams.Add(examPt1);
            await academicsDb.SaveChangesAsync();

            // MarkSheet 1: Class 10-A Math (Submitted)
            var msMath10A = MarkSheet.Create(tenantId, esMath10.Id, sectionId);
            var e1 = MarkEntry.Create(tenantId, msMath10A.Id, studentId, 94.0m, false, false, "Outstanding problem solving");
            var e2 = MarkEntry.Create(tenantId, msMath10A.Id, student2Id, 88.0m, false, false, "Very good performance");
            var e3 = MarkEntry.Create(tenantId, msMath10A.Id, student3Id, 76.5m, false, false, "Consistent improvement");
            msMath10A.AddEntry(e1);
            msMath10A.AddEntry(e2);
            msMath10A.AddEntry(e3);
            msMath10A.Submit(teacherUser.Id, DateTimeOffset.UtcNow);
            academicsDb.MarkSheets.Add(msMath10A);
            academicsDb.MarkEntries.AddRange(e1, e2, e3);

            // MarkSheet 2: Class 10-A Science (Approved)
            var msSci10A = MarkSheet.Create(tenantId, esSci10.Id, sectionId);
            var s1 = MarkEntry.Create(tenantId, msSci10A.Id, studentId, 91.0m, false, false, "Excellent in lab practicals");
            var s2 = MarkEntry.Create(tenantId, msSci10A.Id, student2Id, 85.0m, false, false, "Good concept clarity");
            var s3 = MarkEntry.Create(tenantId, msSci10A.Id, student3Id, 72.0m, false, false, "Needs practice in numericals");
            msSci10A.AddEntry(s1);
            msSci10A.AddEntry(s2);
            msSci10A.AddEntry(s3);
            msSci10A.Submit(teacherUser.Id, DateTimeOffset.UtcNow);
            msSci10A.Approve(adminUser.Id, DateTimeOffset.UtcNow);
            academicsDb.MarkSheets.Add(msSci10A);
            academicsDb.MarkEntries.AddRange(s1, s2, s3);

            // MarkSheet 3: Class 10-A English (Draft)
            var msEng10A = MarkSheet.Create(tenantId, esEng10.Id, sectionId);
            var en1 = MarkEntry.Create(tenantId, msEng10A.Id, studentId, 89.0m, false, false, "Good essay writing");
            var en2 = MarkEntry.Create(tenantId, msEng10A.Id, student2Id, 92.0m, false, false, "Excellent vocabulary");
            var en3 = MarkEntry.Create(tenantId, msEng10A.Id, student3Id, 68.0m, false, false, "Work on grammar");
            msEng10A.AddEntry(en1);
            msEng10A.AddEntry(en2);
            msEng10A.AddEntry(en3);
            academicsDb.MarkSheets.Add(msEng10A);
            academicsDb.MarkEntries.AddRange(en1, en2, en3);

            // MarkSheet 4: Class 10-A Hindi (Published)
            var msHin10A = MarkSheet.Create(tenantId, esHin10.Id, sectionId);
            var h1 = MarkEntry.Create(tenantId, msHin10A.Id, studentId, 95.0m, false, false, "Shandar lekhan");
            var h2 = MarkEntry.Create(tenantId, msHin10A.Id, student2Id, 90.0m, false, false, "Uttam");
            var h3 = MarkEntry.Create(tenantId, msHin10A.Id, student3Id, 80.0m, false, false, "Achha prayas");
            msHin10A.AddEntry(h1);
            msHin10A.AddEntry(h2);
            msHin10A.AddEntry(h3);
            msHin10A.Submit(teacherUser.Id, DateTimeOffset.UtcNow);
            msHin10A.Approve(adminUser.Id, DateTimeOffset.UtcNow);
            msHin10A.Publish(adminUser.Id, DateTimeOffset.UtcNow);
            academicsDb.MarkSheets.Add(msHin10A);
            academicsDb.MarkEntries.AddRange(h1, h2, h3);

            // MarkSheet 5: Class 9-A Math (Draft)
            var msMath9A = MarkSheet.Create(tenantId, esMath9.Id, section9AId);
            var m9_1 = MarkEntry.Create(tenantId, msMath9A.Id, student4Id, 95.0m, false, false, "Top scorer in Class 9");
            msMath9A.AddEntry(m9_1);
            academicsDb.MarkSheets.Add(msMath9A);
            academicsDb.MarkEntries.Add(m9_1);

            await academicsDb.SaveChangesAsync();
        }

        // Exam 2: Term 1
        var examTerm1Id = Guid.Parse("01918342-1234-7000-8000-000000000202");
        var examTerm1 = await academicsDb.Exams.FirstOrDefaultAsync(e => e.Id == examTerm1Id);
        if (examTerm1 == null)
        {
            examTerm1 = Exam.Create(
                tenantId,
                academicYearId,
                null,
                "Term 1 Final Examination",
                "TERM-1",
                new DateOnly(2026, 9, 15),
                new DateOnly(2026, 9, 30));

            examTerm1.AddSubject(ExamSubject.Create(tenantId, examTerm1.Id, subMathId, classRoomId, 100m, 33m, 100m, 1));
            examTerm1.AddSubject(ExamSubject.Create(tenantId, examTerm1.Id, subSciId, classRoomId, 100m, 33m, 100m, 2));
            examTerm1.AddSubject(ExamSubject.Create(tenantId, examTerm1.Id, subEngId, classRoomId, 100m, 33m, 100m, 3));
            examTerm1.AddSubject(ExamSubject.Create(tenantId, examTerm1.Id, subHinId, classRoomId, 100m, 33m, 100m, 4));
            examTerm1.AddSubject(ExamSubject.Create(tenantId, examTerm1.Id, subSstId, classRoomId, 100m, 33m, 100m, 5));

            academicsDb.Exams.Add(examTerm1);
            await academicsDb.SaveChangesAsync();
        }

        // 9. Timetable Slots & Substitutions
        if (!await academicsDb.TimetableSlots.AnyAsync(s => s.TenantId == tenantId))
        {
            var now = DateTimeOffset.UtcNow;
            var staff1Teacher = await recordsDb.Staff.FirstOrDefaultAsync(s => s.Id == staff1Id);
            var staff2Teacher = await recordsDb.Staff.FirstOrDefaultAsync(s => s.EmployeeCode == "EMP002");
            var staff3Teacher = await recordsDb.Staff.FirstOrDefaultAsync(s => s.EmployeeCode == "EMP003");

            var t1Name = staff1Teacher?.FullName ?? "Sunita Sharma";
            var t2Name = staff2Teacher?.FullName ?? "Rajesh Kumar";
            var t3Name = staff3Teacher?.FullName ?? "Anita Deshmukh";

            var t2Id = staff2Teacher?.Id ?? Guid.Parse("01918342-1234-7000-8000-000000000061");
            var t3Id = staff3Teacher?.Id ?? Guid.Parse("01918342-1234-7000-8000-000000000062");

            var periods = new (int Period, string Start, string End)[]
            {
                (1, "08:30", "09:15"),
                (2, "09:15", "10:00"),
                (3, "10:15", "11:00"),
                (4, "11:00", "11:45"),
                (5, "12:30", "01:15"),
                (6, "01:15", "02:00"),
                (7, "02:00", "02:45"),
                (8, "02:45", "03:30"),
            };

            var days = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday };

            foreach (var d in days)
            {
                // Class 10-A
                academicsDb.TimetableSlots.AddRange(
                    new TimetableSlot
                    {
                        Id = Guid.CreateVersion7(),
                        TenantId = tenantId,
                        AcademicYearId = academicYearId,
                        ClassRoomId = classRoomId,
                        SectionId = sectionId,
                        DayOfWeek = d,
                        PeriodNumber = 1,
                        StartTime = "08:30",
                        EndTime = "09:15",
                        SubjectId = subMathId,
                        SubjectName = "Mathematics",
                        SubjectCode = "041",
                        TeacherStaffId = staff1Id,
                        TeacherName = t1Name,
                        RoomNumber = "Room 101",
                        CreatedAt = now,
                        UpdatedAt = now,
                    },
                    new TimetableSlot
                    {
                        Id = Guid.CreateVersion7(),
                        TenantId = tenantId,
                        AcademicYearId = academicYearId,
                        ClassRoomId = classRoomId,
                        SectionId = sectionId,
                        DayOfWeek = d,
                        PeriodNumber = 2,
                        StartTime = "09:15",
                        EndTime = "10:00",
                        SubjectId = subSciId,
                        SubjectName = "Science",
                        SubjectCode = "086",
                        TeacherStaffId = t2Id,
                        TeacherName = t2Name,
                        RoomNumber = "Room 101",
                        CreatedAt = now,
                        UpdatedAt = now,
                    },
                    new TimetableSlot
                    {
                        Id = Guid.CreateVersion7(),
                        TenantId = tenantId,
                        AcademicYearId = academicYearId,
                        ClassRoomId = classRoomId,
                        SectionId = sectionId,
                        DayOfWeek = d,
                        PeriodNumber = 3,
                        StartTime = "10:15",
                        EndTime = "11:00",
                        SubjectId = subEngId,
                        SubjectName = "English",
                        SubjectCode = "184",
                        TeacherStaffId = t3Id,
                        TeacherName = t3Name,
                        RoomNumber = "Room 101",
                        CreatedAt = now,
                        UpdatedAt = now,
                    },
                    new TimetableSlot
                    {
                        Id = Guid.CreateVersion7(),
                        TenantId = tenantId,
                        AcademicYearId = academicYearId,
                        ClassRoomId = classRoomId,
                        SectionId = sectionId,
                        DayOfWeek = d,
                        PeriodNumber = 4,
                        StartTime = "11:00",
                        EndTime = "11:45",
                        SubjectId = subHinId,
                        SubjectName = "Hindi",
                        SubjectCode = "002",
                        TeacherStaffId = staff1Id,
                        TeacherName = t1Name,
                        RoomNumber = "Room 101",
                        CreatedAt = now,
                        UpdatedAt = now,
                    },
                    new TimetableSlot
                    {
                        Id = Guid.CreateVersion7(),
                        TenantId = tenantId,
                        AcademicYearId = academicYearId,
                        ClassRoomId = classRoomId,
                        SectionId = sectionId,
                        DayOfWeek = d,
                        PeriodNumber = 5,
                        StartTime = "12:30",
                        EndTime = "01:15",
                        SubjectId = subSstId,
                        SubjectName = "Social Science",
                        SubjectCode = "087",
                        TeacherStaffId = t2Id,
                        TeacherName = t2Name,
                        RoomNumber = "Room 101",
                        CreatedAt = now,
                        UpdatedAt = now,
                    }
                );

                // Class 9-A
                academicsDb.TimetableSlots.AddRange(
                    new TimetableSlot
                    {
                        Id = Guid.CreateVersion7(),
                        TenantId = tenantId,
                        AcademicYearId = academicYearId,
                        ClassRoomId = class9Id,
                        SectionId = section9AId,
                        DayOfWeek = d,
                        PeriodNumber = 1,
                        StartTime = "08:30",
                        EndTime = "09:15",
                        SubjectId = subEngId,
                        SubjectName = "English",
                        SubjectCode = "184",
                        TeacherStaffId = t3Id,
                        TeacherName = t3Name,
                        RoomNumber = "Room 201",
                        CreatedAt = now,
                        UpdatedAt = now,
                    },
                    new TimetableSlot
                    {
                        Id = Guid.CreateVersion7(),
                        TenantId = tenantId,
                        AcademicYearId = academicYearId,
                        ClassRoomId = class9Id,
                        SectionId = section9AId,
                        DayOfWeek = d,
                        PeriodNumber = 3,
                        StartTime = "10:15",
                        EndTime = "11:00",
                        SubjectId = subSciId,
                        SubjectName = "Science",
                        SubjectCode = "086",
                        TeacherStaffId = t2Id,
                        TeacherName = t2Name,
                        RoomNumber = "Room 201",
                        CreatedAt = now,
                        UpdatedAt = now,
                    }
                );
            }

            // Sample Proxy Substitution for Today
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            academicsDb.TeacherSubstitutions.Add(new TeacherSubstitution
            {
                Id = Guid.CreateVersion7(),
                TenantId = tenantId,
                Date = today,
                SectionId = sectionId,
                PeriodNumber = 2,
                SubjectName = "Science",
                OriginalTeacherStaffId = t2Id,
                OriginalTeacherName = t2Name,
                SubstituteTeacherStaffId = t3Id,
                SubstituteTeacherName = t3Name,
                Reason = "Approved Casual Leave",
                Status = "Assigned",
                CreatedAt = now,
                UpdatedAt = now,
            });

            await academicsDb.SaveChangesAsync();
        }

        return new
        {
            status = "Seeded",
            tenant = new { id = tenantId, name = school.Name, code = school.Code },
            accounts = new List<object>
            {
                new { role = "SchoolAdmin", loginType = "Email + Password", identifier = adminEmail, password = "Vidyalaya@2026" },
                new { role = "Teacher", loginType = "Email + Password", identifier = teacherEmail, password = "Teacher@2026", assignedClass = "Class 10-A" },
                new { role = "Parent", loginType = "Mobile + PIN", identifier = parentMobile, child = "Aarav Sharma (Class 10-A, Roll 01)" }
            }
        };
    }
}
