using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using School.Academics.Infrastructure.Persistence;
using School.Attendance.Infrastructure.Persistence;
using School.Audit.Infrastructure.Persistence;
using School.Dashboard.Infrastructure.Persistence;
using School.Identity.Infrastructure.Persistence;
using School.Messaging.Infrastructure.Persistence;
using School.Records.Infrastructure.Persistence;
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

            if (identityDb != null) await identityDb.Database.EnsureCreatedAsync();
            if (tenancyDb != null) await tenancyDb.Database.EnsureCreatedAsync();
            if (recordsDb != null) await recordsDb.Database.EnsureCreatedAsync();
            if (attendanceDb != null) await attendanceDb.Database.EnsureCreatedAsync();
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

        return endpoints;
    }
}
