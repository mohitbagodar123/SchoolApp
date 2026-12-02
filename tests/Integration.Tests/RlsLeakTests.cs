using FluentAssertions;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace School.Integration.Tests;

public sealed class RlsLeakTests : IAsyncLifetime
{
    private PostgreSqlContainer? _container;
    private string? _adminConnectionString;
    private string? _appConnectionString;
    private bool _isAvailable;

    public async Task InitializeAsync()
    {
        var envConn = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        if (!string.IsNullOrWhiteSpace(envConn))
        {
            _adminConnectionString = envConn;
        }
        else
        {
            try
            {
                _container = new PostgreSqlBuilder()
                    .WithImage("postgres:16-alpine")
                    .WithDatabase("vidyalaya_rls_test")
                    .WithUsername("postgres")
                    .WithPassword("postgres")
                    .Build();

                await _container.StartAsync();
                _adminConnectionString = _container.GetConnectionString();
            }
            catch
            {
                // Gracefully skip when neither TEST_POSTGRES_CONNECTION nor Docker is available.
                _isAvailable = false;
                return;
            }
        }

        await ApplyMigrationsAsync(_adminConnectionString);

        var builder = new NpgsqlConnectionStringBuilder(_adminConnectionString)
        {
            Username = "school_app",
            Password = "school_app_dev"
        };
        _appConnectionString = builder.ConnectionString;
        _isAvailable = true;
    }

    public async Task DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }

    private static async Task ApplyMigrationsAsync(string adminConnectionString)
    {
        var repoRoot = FindRepoRoot();
        var scripts = new[]
        {
            Path.Combine(repoRoot, "db", "migrations", "0000_roles_and_rls_helpers.sql"),
            Path.Combine(repoRoot, "db", "migrations", "0002_baseline_schema.sql"),
            Path.Combine(repoRoot, "db", "migrations", "0003_rls_and_index_hardening.sql")
        };

        await using var conn = new NpgsqlConnection(adminConnectionString);
        await conn.OpenAsync();

        foreach (var path in scripts)
        {
            var lines = await File.ReadAllLinesAsync(path);
            var sql = string.Join(
                Environment.NewLine,
                lines.Where(line => !line.TrimStart().StartsWith('\\')));
            await using var cmd = new NpgsqlCommand(sql, conn);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Vidyalaya.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Could not locate repository root.");
    }

    [Fact]
    public async Task Rls_EnforcesTenantIsolation_AndFailsClosedWhenUnset()
    {
        if (!_isAvailable)
        {
            return;
        }

        var tenantA = Guid.CreateVersion7();
        var tenantB = Guid.CreateVersion7();
        var yearA = Guid.CreateVersion7();
        var yearB = Guid.CreateVersion7();
        var examA = Guid.CreateVersion7();
        var examB = Guid.CreateVersion7();
        var holidayA = Guid.CreateVersion7();
        var holidayB = Guid.CreateVersion7();

        await SeedTenantRowsAsync(tenantA, tenantB, yearA, yearB, examA, examB, holidayA, holidayB);

        await using var appConn = new NpgsqlConnection(_appConnectionString);
        await appConn.OpenAsync();

        // 1. Tenant A sees only Tenant A rows
        await using (var txA = await appConn.BeginTransactionAsync())
        {
            await SetTenantAsync(appConn, txA, tenantA);
            (await CountRowsAsync(appConn, txA, "academics.exams")).Should().Be(1);
            (await CountRowsAsync(appConn, txA, "attendance.school_holidays")).Should().Be(1);
            await txA.CommitAsync();
        }

        // 2. Unset app.tenant_id ('') returns 0 rows and does not throw UUID cast error
        await using (var txUnset = await appConn.BeginTransactionAsync())
        {
            await SetTenantAsync(appConn, txUnset, null);
            (await CountRowsAsync(appConn, txUnset, "academics.exams")).Should().Be(0);
            (await CountRowsAsync(appConn, txUnset, "attendance.school_holidays")).Should().Be(0);
            await txUnset.CommitAsync();
        }

        // 3. Cross-tenant write fails WITH CHECK (42501)
        await using (var txCross = await appConn.BeginTransactionAsync())
        {
            await SetTenantAsync(appConn, txCross, tenantA);
            await using var cmd = new NpgsqlCommand(
                """
                INSERT INTO attendance.school_holidays ("Id", "TenantId", "Date", "Name", "IsPaidHoliday", "CreatedAt", "UpdatedAt")
                VALUES (@id, @tenantB, '2026-10-02', 'Cross Tenant Leak', false, now(), now())
                """,
                appConn, txCross);
            cmd.Parameters.AddWithValue("id", Guid.CreateVersion7());
            cmd.Parameters.AddWithValue("tenantB", tenantB);

            var act = () => cmd.ExecuteNonQueryAsync();
            var ex = await act.Should().ThrowAsync<PostgresException>();
            ex.Which.SqlState.Should().Be("42501");
        }
    }

    [Fact]
    public async Task Rls_ChildTables_EnforceParentTenantIsolation()
    {
        if (!_isAvailable)
        {
            return;
        }

        var tenantA = Guid.CreateVersion7();
        var tenantB = Guid.CreateVersion7();
        var scaleA = Guid.CreateVersion7();
        var scaleB = Guid.CreateVersion7();

        await using (var adminConn = new NpgsqlConnection(_adminConnectionString))
        {
            await adminConn.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                """
                INSERT INTO academics.grade_scales ("Id", "TenantId", "Name", "Type", "IsDefault", "CreatedAt", "UpdatedAt")
                VALUES (@sA, @tA, 'Scale A', 'Letter', true, now(), now()),
                       (@sB, @tB, 'Scale B', 'Letter', true, now(), now());

                INSERT INTO academics.grade_bands ("GradeScaleId", "MinPercentage", "MaxPercentage", "GradeLabel", "GradePoint")
                VALUES (@sA, 90, 100, 'A+', 10),
                       (@sB, 90, 100, 'A+', 10);
                """,
                adminConn);
            cmd.Parameters.AddWithValue("sA", scaleA);
            cmd.Parameters.AddWithValue("sB", scaleB);
            cmd.Parameters.AddWithValue("tA", tenantA);
            cmd.Parameters.AddWithValue("tB", tenantB);
            await cmd.ExecuteNonQueryAsync();
        }

        await using var appConn = new NpgsqlConnection(_appConnectionString);
        await appConn.OpenAsync();

        await using (var txA = await appConn.BeginTransactionAsync())
        {
            await SetTenantAsync(appConn, txA, tenantA);
            (await CountRowsAsync(appConn, txA, "academics.grade_bands")).Should().Be(1);
            await txA.CommitAsync();
        }

        await using (var txUnset = await appConn.BeginTransactionAsync())
        {
            await SetTenantAsync(appConn, txUnset, null);
            (await CountRowsAsync(appConn, txUnset, "academics.grade_bands")).Should().Be(0);
            await txUnset.CommitAsync();
        }
    }

    private async Task SeedTenantRowsAsync(
        Guid tenantA,
        Guid tenantB,
        Guid yearA,
        Guid yearB,
        Guid examA,
        Guid examB,
        Guid holidayA,
        Guid holidayB)
    {
        await using var adminConn = new NpgsqlConnection(_adminConnectionString);
        await adminConn.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            """
            INSERT INTO academics.exams ("Id", "TenantId", "AcademicYearId", "Name", "Code", "StartDate", "EndDate", "Status", "CreatedAt", "UpdatedAt")
            VALUES (@examA, @tA, @yA, 'Exam A', 'EXA', '2026-10-01', '2026-10-10', 'Draft', now(), now()),
                   (@examB, @tB, @yB, 'Exam B', 'EXB', '2026-10-01', '2026-10-10', 'Draft', now(), now());

            INSERT INTO attendance.school_holidays ("Id", "TenantId", "Date", "Name", "IsPaidHoliday", "CreatedAt", "UpdatedAt")
            VALUES (@hA, @tA, '2026-08-15', 'Holiday A', false, now(), now()),
                   (@hB, @tB, '2026-08-15', 'Holiday B', false, now(), now());
            """,
            adminConn);
        cmd.Parameters.AddWithValue("tA", tenantA);
        cmd.Parameters.AddWithValue("tB", tenantB);
        cmd.Parameters.AddWithValue("yA", yearA);
        cmd.Parameters.AddWithValue("yB", yearB);
        cmd.Parameters.AddWithValue("examA", examA);
        cmd.Parameters.AddWithValue("examB", examB);
        cmd.Parameters.AddWithValue("hA", holidayA);
        cmd.Parameters.AddWithValue("hB", holidayB);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task SetTenantAsync(NpgsqlConnection conn, NpgsqlTransaction tx, Guid? tenantId)
    {
        await using var cmd = new NpgsqlCommand("SELECT set_config('app.tenant_id', @tenant, true);", conn, tx);
        cmd.Parameters.AddWithValue("tenant", tenantId?.ToString() ?? string.Empty);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<long> CountRowsAsync(NpgsqlConnection conn, NpgsqlTransaction tx, string table)
    {
        await using var cmd = new NpgsqlCommand($"SELECT count(*) FROM {table};", conn, tx);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }
}
