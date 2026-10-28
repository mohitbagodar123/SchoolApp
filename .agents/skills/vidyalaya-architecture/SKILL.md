---
name: vidyalaya-architecture
description: Architectural standards, module layering rules, CQRS pipeline pattern, outbox messaging, and NetArchTest boundary enforcement for Vidyalaya.
---

# Vidyalaya Architecture & Modular Monolith Standards

## 1. Modular Monolith Principles

Vidyalaya is designed as an ASP.NET Core modular monolith where:
- Each functional domain is an isolated module:
  - `Identity` (Users, OTP, JWT, device sessions, RBAC)
  - `Tenancy` (Schools, academic years, classes, sections, subjects, CSV import)
  - `Records` (Students, guardians, staff, teaching assignments, consent)
  - `Attendance` (Daily & period attendance, cut-off rules, audit, sync)
  - `Academics` (Exams, mark sheets, report cards via QuestPDF)
  - `Messaging` (FCM push, DLT SMS gateway, retries, templates)
  - `Audit` (Append-only audit trail)
  - `Dashboard` (Read models & metrics)
- Modules must **only** reference other modules via `<Module>.Contracts`.
- No shared database tables or cross-schema foreign keys (except to `tenancy.school(id)` and `identity.user(id)`).

## 2. CQRS Handler Pattern (No MediatR)

Handlers are plain classes implementing:
```csharp
public interface ICommandHandler<in TCommand, TResult>
{
    Task<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken);
}

public interface IQueryHandler<in TQuery, TResult>
{
    Task<Result<TResult>> HandleAsync(TQuery query, CancellationToken cancellationToken);
}
```

The execution pipeline wraps handlers with decorators in this specific order:
1. `LoggingDecorator`: Logs entry, execution time, and outcome with masked PII.
2. `ValidationDecorator`: Executes FluentValidation rules before execution.
3. `AuthorizationDecorator`: Checks role and permission claims (`IPermissionChecker`).
4. `TenantTransactionDecorator`: Opens transaction and sets PostgreSQL session tenant context.
5. `IdempotencyDecorator`: Checks incoming `idempotency_key` / `op_id` to replay previous response if already executed.
6. `AuditDecorator`: Emits audit log rows for state-changing commands.

## 3. Architecture Tests (NetArchTest)

CI automatically verifies:
- `Mod.Domain` has no dependencies on `Mod.Infrastructure`, `Microsoft.EntityFrameworkCore`, or `Microsoft.AspNetCore`.
- Modules do not reference internal implementation assemblies of other modules.
- `ISystemScope` is only accessible from approved whitelist namespaces (Platform operator & Outbox worker).
