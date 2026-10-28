using System.Data.Common;
using System.Runtime.CompilerServices;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using School.SharedKernel.MultiTenancy;
using Xunit;

namespace School.SharedKernel.Tests.MultiTenancy;

public class TenantInterceptorTests
{
    [Fact]
    public void TransactionStarted_WhenTenantMissingAndNoSystemScope_ShouldThrowTenantContextMissingException()
    {
        // Arrange
        var tenantContext = new TenantContext(); // empty
        var systemScope = new SystemScope();     // inactive
        var interceptor = new TenantTransactionInterceptor(tenantContext, systemScope, NullLogger<TenantTransactionInterceptor>.Instance);

        var fakeEventData = (TransactionEndEventData)RuntimeHelpers.GetUninitializedObject(typeof(TransactionEndEventData));
        var fakeTx = new FakeDbTransaction();

        // Act
        var act = () => interceptor.TransactionStarted(null!, fakeEventData, fakeTx);

        // Assert
        act.Should().Throw<TenantContextMissingException>()
            .WithMessage("*Tenant context is required*");
    }

    [Fact]
    public void TransactionStarted_WhenSystemScopeActive_ShouldNotThrowEvenIfTenantMissing()
    {
        // Arrange
        var tenantContext = new TenantContext(); // empty
        var systemScope = new SystemScope();
        using var scope = systemScope.Begin("Background Hangfire job");
        var interceptor = new TenantTransactionInterceptor(tenantContext, systemScope, NullLogger<TenantTransactionInterceptor>.Instance);

        var fakeEventData = (TransactionEndEventData)RuntimeHelpers.GetUninitializedObject(typeof(TransactionEndEventData));
        var fakeTx = new FakeDbTransaction();

        // Act
        var act = () => interceptor.TransactionStarted(null!, fakeEventData, fakeTx);

        // Assert
        act.Should().NotThrow();
    }

    private sealed class FakeDbTransaction : DbTransaction
    {
        public override System.Data.IsolationLevel IsolationLevel => System.Data.IsolationLevel.ReadCommitted;
        protected override DbConnection? DbConnection => null;
        public override void Commit() { }
        public override void Rollback() { }
    }
}
