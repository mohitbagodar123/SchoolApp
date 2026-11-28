using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using School.Academics.Infrastructure.Persistence;
using School.Attendance.Infrastructure.Persistence;
using School.Audit.Infrastructure.Persistence;
using School.Dashboard.Infrastructure.Persistence;
using School.Identity.Application.Common;
using School.Identity.Domain.Entities;
using School.Identity.Infrastructure.Persistence;
using School.Messaging.Infrastructure.Persistence;
using School.Records.Domain.Entities;
using School.Records.Infrastructure.Persistence;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;
using School.Tenancy.Domain.Entities;
using School.Tenancy.Infrastructure.Persistence;

namespace School.Host.Api;

public static class DevEndpoints
{
    public static IEndpointRouteBuilder MapDevEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/dev")
            .WithTags("Development & Database Initialization");

        // Initialize all database schemas & tables in PostgreSQL
        group.MapPost("/init-db", async (IServiceProvider sp) =>
        {
            using var scope = sp.CreateScope();
            var identityDb = scope.ServiceProvider.GetService<IdentityDbContext>();
            var tenancyDb = scope.ServiceProvider.GetService<TenancyDbContext>();
            var recordsDb = scope.ServiceProvider.GetService<RecordsDbContext>();
            var attendanceDb = scope.ServiceProvider.GetService<AttendanceDbContext>();
            var academicsDb = scope.ServiceProvider.GetService<AcademicsDbContext>();
            var messagingDb = scope.ServiceProvider.GetService<MessagingDbContext>();
            var auditDb = scope.ServiceProvider.GetService<AuditDbContext>();
            var dashboardDb = scope.ServiceProvider.GetService<DashboardDbContext>();
            var outboxDb = scope.ServiceProvider.GetService<PlatformOutboxDbContext>();

            if (outboxDb != null) await outboxDb.Database.EnsureCreatedAsync();
            if (identityDb != null) await identityDb.Database.EnsureCreatedAsync();
            if (tenancyDb != null) await tenancyDb.Database.EnsureCreatedAsync();
            if (recordsDb != null) await recordsDb.Database.EnsureCreatedAsync();
            if (attendanceDb != null)
            {
                await attendanceDb.Database.EnsureCreatedAsync();
                if (attendanceDb.Database.IsNpgsql())
                {
                    await attendanceDb.Database.ExecuteSqlRawAsync(
                        "CREATE SEQUENCE IF NOT EXISTS attendance.sync_seq_generator START WITH 1 INCREMENT BY 1;");
                }
            }
            if (academicsDb != null) await academicsDb.Database.EnsureCreatedAsync();
            if (messagingDb != null) await messagingDb.Database.EnsureCreatedAsync();
            if (auditDb != null) await auditDb.Database.EnsureCreatedAsync();
            if (dashboardDb != null) await dashboardDb.Database.EnsureCreatedAsync();

            return Results.Ok(new
            {
                status = "Initialized",
                message = "All 8 module databases and schemas verified and created in PostgreSQL (identity, tenancy, records, attendance, academics, messaging, audit, dashboard)."
            });
        }).WithName("DevInitDatabase");

        // Seed comprehensive demo tenant and role accounts for local manual testing
        group.MapPost("/seed-demo", async (IServiceProvider sp) =>
        {
            using var scope = sp.CreateScope();
            var systemScope = scope.ServiceProvider.GetRequiredService<ISystemScope>();
            using var sysScope = systemScope.Begin("Dev seed demo tenant and users");
            var identityDb = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            var tenancyDb = scope.ServiceProvider.GetRequiredService<TenancyDbContext>();
            var recordsDb = scope.ServiceProvider.GetRequiredService<RecordsDbContext>();
            var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

            // 1. Tenant: Delhi Public School
            var tenantId = Guid.Parse("01918342-1234-7000-8000-000000000001");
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
                    SmsMonthlyCap = 10000,
                    ContactEmail = "principal@dpsbokaro.com",
                    ContactMobile = "+919876540001",
                    Status = "Active",
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                };
                tenancyDb.Schools.Add(school);
                await tenancyDb.SaveChangesAsync();
            }

            // 2. Academic Year, Class and Section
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
                    Mobile = "9876540002",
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

            // 5. Parent User & Linked Student
            var parentMobile = "9876543210";
            var parentUser = await identityDb.Users.FirstOrDefaultAsync(u => u.Mobile == parentMobile);
            if (parentUser == null)
            {
                parentUser = new User
                {
                    Id = Guid.Parse("01918342-1234-7000-8000-000000000030"),
                    Mobile = parentMobile,
                    Email = "vikram.sharma@example.com",
                    PasswordHash = null, // OTP based login!
                    IsSuperAdmin = false,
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

            // 6. Records Module: Student & Guardian Link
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

            return Results.Ok(new
            {
                status = "Seeded",
                tenant = new { id = tenantId, name = school.Name, code = school.Code },
                accounts = new List<object>
                {
                    new { role = "SchoolAdmin", loginType = "Email + Password", identifier = adminEmail, password = "Vidyalaya@2026" },
                    new { role = "Teacher", loginType = "Email + Password", identifier = teacherEmail, password = "Teacher@2026", assignedClass = "Class 10-A" },
                    new { role = "Parent", loginType = "Mobile + SMS OTP", identifier = parentMobile, child = "Aarav Sharma (Class 10-A, Roll 01)" }
                }
            });
        }).WithName("DevSeedDemo");

        return endpoints;
    }
}
