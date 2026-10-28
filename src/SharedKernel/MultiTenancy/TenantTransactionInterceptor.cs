using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace School.SharedKernel.MultiTenancy;

public class TenantTransactionInterceptor : DbTransactionInterceptor
{
    private readonly ITenantContext _tenantContext;
    private readonly ISystemScope _systemScope;
    private readonly ILogger<TenantTransactionInterceptor> _logger;

    public TenantTransactionInterceptor(
        ITenantContext tenantContext,
        ISystemScope systemScope,
        ILogger<TenantTransactionInterceptor> logger)
    {
        _tenantContext = tenantContext;
        _systemScope = systemScope;
        _logger = logger;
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

    private void ApplyTenantContext(DbTransaction? transaction)
    {
        if (_systemScope.IsActive)
        {
            _logger.LogInformation("System scope active. Bypassing tenant context injection. Reason: {Reason}", _systemScope.Reason);
            return;
        }

        if (!_tenantContext.HasTenant || _tenantContext.TenantId is null)
        {
            throw new TenantContextMissingException("Tenant context is required for database transactions but was not resolved.");
        }

        if (transaction is null)
        {
            throw new InvalidOperationException("Active DbTransaction instance was null.");
        }

        using var cmd = transaction.Connection?.CreateCommand();
        if (cmd is null)
        {
            throw new InvalidOperationException("Could not create database command on active transaction connection.");
        }

        cmd.Transaction = transaction;
        cmd.CommandText = "SELECT set_config('app.tenant_id', @tenant_id, true);";

        var param = cmd.CreateParameter();
        param.ParameterName = "@tenant_id";
        param.Value = _tenantContext.TenantId.Value.ToString();
        cmd.Parameters.Add(param);

        cmd.ExecuteNonQuery();
        _logger.LogDebug("Tenant context set to {TenantId} for transaction", _tenantContext.TenantId.Value);
    }

    private async Task ApplyTenantContextAsync(DbTransaction? transaction, CancellationToken cancellationToken)
    {
        if (_systemScope.IsActive)
        {
            _logger.LogInformation("System scope active. Bypassing tenant context injection. Reason: {Reason}", _systemScope.Reason);
            return;
        }

        if (!_tenantContext.HasTenant || _tenantContext.TenantId is null)
        {
            throw new TenantContextMissingException("Tenant context is required for database transactions but was not resolved.");
        }

        if (transaction is null)
        {
            throw new InvalidOperationException("Active DbTransaction instance was null.");
        }

        using var cmd = transaction.Connection?.CreateCommand();
        if (cmd is null)
        {
            throw new InvalidOperationException("Could not create database command on active transaction connection.");
        }

        cmd.Transaction = transaction;
        cmd.CommandText = "SELECT set_config('app.tenant_id', @tenant_id, true);";

        var param = cmd.CreateParameter();
        param.ParameterName = "@tenant_id";
        param.Value = _tenantContext.TenantId.Value.ToString();
        cmd.Parameters.Add(param);

        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogDebug("Tenant context set to {TenantId} for transaction", _tenantContext.TenantId.Value);
    }
}
