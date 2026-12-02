using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace School.SharedKernel.MultiTenancy;

/// <summary>
/// Ensures PostgreSQL session/transaction tenant context (<c>app.tenant_id</c>) is injected
/// both inside explicit EF Core transactions (transaction-local) and on autocommit PostgreSQL
/// commands (with cleanup before the connection returns to the pool).
/// </summary>
public class TenantTransactionInterceptor : DbTransactionInterceptor, IDbCommandInterceptor, IDbConnectionInterceptor
{
    private readonly ITenantContext _tenantContext;
    private readonly ISystemScope _systemScope;
    private readonly ILogger<TenantTransactionInterceptor> _logger;
    private readonly string? _defaultConnectionString;
    private readonly string? _systemScopeConnectionString;

    public TenantTransactionInterceptor(
        ITenantContext tenantContext,
        ISystemScope systemScope,
        ILogger<TenantTransactionInterceptor> logger,
        IConfiguration? configuration = null)
    {
        _tenantContext = tenantContext;
        _systemScope = systemScope;
        _logger = logger;
        _defaultConnectionString = configuration?.GetConnectionString("Default");
        _systemScopeConnectionString = configuration?.GetConnectionString("SystemScope");
    }

    public InterceptionResult ConnectionOpening(
        DbConnection connection,
        ConnectionEventData eventData,
        InterceptionResult result)
    {
        ApplyConnectionScope(connection);
        return result;
    }

    public ValueTask<InterceptionResult> ConnectionOpeningAsync(
        DbConnection connection,
        ConnectionEventData eventData,
        InterceptionResult result,
        CancellationToken cancellationToken = default)
    {
        ApplyConnectionScope(connection);
        return ValueTask.FromResult(result);
    }

    private void ApplyConnectionScope(DbConnection connection)
    {
        if (connection is not NpgsqlConnection npgsqlConn || npgsqlConn.State != ConnectionState.Closed)
        {
            return;
        }

        if (_systemScope.IsActive && !string.IsNullOrWhiteSpace(_systemScopeConnectionString))
        {
            npgsqlConn.ConnectionString = _systemScopeConnectionString;
        }
        else if (!_systemScope.IsActive && !string.IsNullOrWhiteSpace(_defaultConnectionString))
        {
            npgsqlConn.ConnectionString = _defaultConnectionString;
        }
    }

    public override DbTransaction TransactionStarted(
        DbConnection connection,
        TransactionEndEventData eventData,
        DbTransaction result)
    {
        ArgumentNullException.ThrowIfNull(eventData);

        var tx = result ?? eventData.Transaction ?? throw new InvalidOperationException("Transaction cannot be null.");
        ApplyTenantContext(tx);
        return base.TransactionStarted(connection, eventData, tx);
    }

    public override async ValueTask<DbTransaction> TransactionStartedAsync(
        DbConnection connection,
        TransactionEndEventData eventData,
        DbTransaction result,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventData);

        var tx = result ?? eventData.Transaction ?? throw new InvalidOperationException("Transaction cannot be null.");
        await ApplyTenantContextAsync(tx, cancellationToken).ConfigureAwait(false);
        return await base.TransactionStartedAsync(connection, eventData, tx, cancellationToken).ConfigureAwait(false);
    }

    public InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        ArgumentNullException.ThrowIfNull(command);
        ApplyCommandTenantContext(command);
        return result;
    }

    public async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await ApplyCommandTenantContextAsync(command, cancellationToken).ConfigureAwait(false);
        return result;
    }

    public InterceptionResult<int> NonQueryExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result)
    {
        ArgumentNullException.ThrowIfNull(command);
        ApplyCommandTenantContext(command);
        return result;
    }

    public async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await ApplyCommandTenantContextAsync(command, cancellationToken).ConfigureAwait(false);
        return result;
    }

    public InterceptionResult<object> ScalarExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object> result)
    {
        ArgumentNullException.ThrowIfNull(command);
        ApplyCommandTenantContext(command);
        return result;
    }

    public async ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object> result,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await ApplyCommandTenantContextAsync(command, cancellationToken).ConfigureAwait(false);
        return result;
    }

    public InterceptionResult ConnectionClosing(DbConnection connection, ConnectionEventData eventData, InterceptionResult result)
    {
        TryResetConnectionTenantContext(connection);
        return result;
    }

    public async ValueTask<InterceptionResult> ConnectionClosingAsync(
        DbConnection connection,
        ConnectionEventData eventData,
        InterceptionResult result)
    {
        await TryResetConnectionTenantContextAsync(connection).ConfigureAwait(false);
        return result;
    }

    private void ApplyTenantContext(DbTransaction? transaction)
    {
        var tenantId = ResolveRequiredTransactionTenantId();
        if (transaction is null)
        {
            throw new InvalidOperationException("Active DbTransaction instance was null.");
        }

        if (tenantId is null && transaction.Connection is not NpgsqlConnection)
        {
            return;
        }

        var connection = transaction.Connection
            ?? throw new InvalidOperationException("Could not create database command on active transaction connection.");

        ExecuteTenantConfig(connection, transaction, tenantId, isLocal: true);
    }

    private async Task ApplyTenantContextAsync(DbTransaction? transaction, CancellationToken cancellationToken)
    {
        var tenantId = ResolveRequiredTransactionTenantId();
        if (transaction is null)
        {
            throw new InvalidOperationException("Active DbTransaction instance was null.");
        }

        if (tenantId is null && transaction.Connection is not NpgsqlConnection)
        {
            return;
        }

        var connection = transaction.Connection
            ?? throw new InvalidOperationException("Could not create database command on active transaction connection.");

        await ExecuteTenantConfigAsync(connection, transaction, tenantId, isLocal: true, cancellationToken).ConfigureAwait(false);
    }

    private Guid? ResolveRequiredTransactionTenantId()
    {
        if (_systemScope.IsActive)
        {
            _logger.LogDebug("System scope active. Reason: {Reason}", _systemScope.Reason);
            return _tenantContext.HasTenant ? _tenantContext.TenantId : null;
        }

        if (!_tenantContext.HasTenant || _tenantContext.TenantId is null)
        {
            throw new TenantContextMissingException("Tenant context is required for database transactions but was not resolved.");
        }

        return _tenantContext.TenantId.Value;
    }

    private void ApplyCommandTenantContext(DbCommand command)
    {
        if (command.Transaction is not null || command.Connection is not NpgsqlConnection conn || conn.State != ConnectionState.Open)
        {
            return;
        }

        var tenantId = ResolveOptionalCommandTenantId();
        ExecuteTenantConfig(conn, transaction: null, tenantId, isLocal: false);
    }

    private async Task ApplyCommandTenantContextAsync(DbCommand command, CancellationToken cancellationToken)
    {
        if (command.Transaction is not null || command.Connection is not NpgsqlConnection conn || conn.State != ConnectionState.Open)
        {
            return;
        }

        var tenantId = ResolveOptionalCommandTenantId();
        await ExecuteTenantConfigAsync(conn, transaction: null, tenantId, isLocal: false, cancellationToken).ConfigureAwait(false);
    }

    private Guid? ResolveOptionalCommandTenantId()
    {
        if (_tenantContext.HasTenant && _tenantContext.TenantId is { } tid)
        {
            return tid;
        }

        return null;
    }

    private void TryResetConnectionTenantContext(DbConnection connection)
    {
        if (connection is not NpgsqlConnection conn || conn.State != ConnectionState.Open)
        {
            return;
        }

        try
        {
            ExecuteTenantConfig(conn, transaction: null, tenantId: null, isLocal: false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to reset PostgreSQL tenant context on connection close.");
        }
    }

    private async Task TryResetConnectionTenantContextAsync(DbConnection connection)
    {
        if (connection is not NpgsqlConnection conn || conn.State != ConnectionState.Open)
        {
            return;
        }

        try
        {
            await ExecuteTenantConfigAsync(conn, transaction: null, tenantId: null, isLocal: false, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to reset PostgreSQL tenant context on connection close.");
        }
    }

    private void ExecuteTenantConfig(DbConnection connection, DbTransaction? transaction, Guid? tenantId, bool isLocal)
    {
        using var cmd = BuildTenantConfigCommand(connection, transaction, tenantId, isLocal);
        cmd.ExecuteNonQuery();
        LogTenantConfigApplied(tenantId);
    }

    private async Task ExecuteTenantConfigAsync(
        DbConnection connection,
        DbTransaction? transaction,
        Guid? tenantId,
        bool isLocal,
        CancellationToken cancellationToken)
    {
        await using var cmd = BuildTenantConfigCommand(connection, transaction, tenantId, isLocal);
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        LogTenantConfigApplied(tenantId);
    }

    private static DbCommand BuildTenantConfigCommand(
        DbConnection connection,
        DbTransaction? transaction,
        Guid? tenantId,
        bool isLocal)
    {
        var cmd = connection.CreateCommand();
        cmd.Transaction = transaction;

        if (tenantId is { } tid)
        {
            cmd.CommandText = isLocal
                ? "SELECT set_config('app.tenant_id', @tenant_id, true);"
                : "SELECT set_config('app.tenant_id', @tenant_id, false);";
            var param = cmd.CreateParameter();
            param.ParameterName = "@tenant_id";
            param.Value = tid.ToString();
            cmd.Parameters.Add(param);
        }
        else
        {
            cmd.CommandText = isLocal
                ? "SELECT set_config('app.tenant_id', '', true);"
                : "SELECT set_config('app.tenant_id', '', false);";
        }

        return cmd;
    }

    private void LogTenantConfigApplied(Guid? tenantId)
    {
        if (tenantId is { } tid)
        {
            _logger.LogDebug("Tenant context set to {TenantId}", tid);
        }
    }
}
