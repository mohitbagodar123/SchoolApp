---
name: senior-code-guardian
description: >-
  Enforces senior-level software engineering practices, scenario-appropriate design patterns,
  Vidyalaya architectural & multi-tenancy rules, and the strict no-unsolicited-refactoring policy
  whenever writing or reviewing backend (.NET 10) or Flutter code.
---

# Senior Code Guardian

Use this skill whenever designing, implementing, or reviewing new features, bug fixes, or modules in Vidyalaya.

## 1. Non-Negotiable Guardrails

1. **No Unsolicited Refactoring**:
   - NEVER refactor, rename, reorganize, or "clean up" existing working files or classes outside the explicit scope of the user's request.
   - Keep diffs surgical and minimal. If existing code has minor style differences, match its surrounding style rather than rewriting it.
2. **Modular Monolith Boundaries (ADR-2)**:
   - Cross-module communication MUST go only through `<Module>.Contracts` (interfaces, DTOs, integration events).
   - `<Module>.Domain` MUST have zero dependencies on EF Core, ASP.NET Core, or other modules' internals.
   - Never use `MediatR`; use `ICommandHandler<TCommand, TResult>` and `IQueryHandler<TQuery, TResult>`.
3. **Multi-Tenancy & RLS Safety (ADR-7)**:
   - Every tenant-owned entity must carry `TenantId`, use `Guid.CreateVersion7()` for IDs, and be backed by `TenantTransactionInterceptor`.
   - In EF Core `HasQueryFilter`, NEVER access `.Value` on a nullable `ITenantContext.TenantId` (write `e.TenantId == _tenantContext.TenantId` or guard without `.Value`, so unset `TenantId` never throws `Nullable object must have a value`).
   - Use `ISystemScope` only in approved cross-module lookup services or background workers, paired with `.IgnoreQueryFilters()` and explicit `TenantId` predicates when querying a specific tenant.
4. **Security & Privacy**:
   - Never log PII (passwords, OTPs, mobile numbers, student/guardian details) in plain text.
   - Require authorization on API route groups (`.RequireAuthorization()`) unless explicitly public/webhook (e.g., OTP request, DLR webhook).

## 2. Design Pattern Selection Matrix

Choose the simplest pattern that solves the problem cleanly—avoid speculative abstraction:

| Scenario | Recommended Pattern | Where in Vidyalaya |
|---|---|---|
| Business state transitions & invariants | **Rich Domain Model + Factory Method** (`Create(...)`, private setters, domain methods returning `Result` or throwing domain rule violations) | `Mod.Domain/Entities` |
| State-changing operation / read query | **CQRS Handler** (`ICommandHandler<,>` / `IQueryHandler<,>`) + **FluentValidation** | `Mod.Application/Commands` & `Queries` |
| Retry-safe offline/webhook mutation | **Idempotent Command** (`IIdempotentCommand<TResult>` with `OpId`) | `Mod.Application/Commands` |
| Cross-module async workflow / SMS / Push | **Transactional Outbox** (`IOutboxWriter.EnqueueAsync`) | `Mod.Application` -> `platform.outbox` |
| External provider (SMS, FCM, UPI, PDF, Storage) | **Port & Adapter** (interface in `Mod.Application`, implementation in `Mod.Infrastructure`) | `Mod.Application/Common` & `Mod.Infrastructure/Services` |
| Multiple interchangeable algorithms/channels/rules | **Strategy + Dictionary/Factory** (avoid repeated `if/else` chains) | `Mod.Application` / `Mod.Infrastructure` |
| Cross-cutting pipeline behavior | **Decorator / Interceptor** (e.g., `TenantTransactionInterceptor`) | `SharedKernel` |
| Offline mobile write & background sync | **Offline Queue + Optimistic UI** (Drift local DB + UUIDv7 `op_id` + `sync_engine`) | `apps/school_app` & `packages/sync_engine` |

## 3. Senior Engineering Code Checklist

Before finishing any code change, verify:
- [ ] **No unrequested refactoring**: `git diff` touches only files required for the current task.
- [ ] **Clean structure**: Single-purpose classes, small methods, shallow nesting, early returns, explicit null/bounds checks.
- [ ] **No duplicate logic** inside the newly written code.
- [ ] **Consistent error handling**: Expected validation/not-found/conflict cases return `Result<T>.Failure(Error...)` with appropriate `ErrorType`.
- [ ] **Async discipline**: `CancellationToken` forwarded to all async calls; `.ConfigureAwait(false)` used in `SharedKernel` and `Infrastructure`.
- [ ] **Flutter discipline**: Uses `AppColors`/`AppTypography` tokens from `design_system`, `Border.all(...)` in `BoxDecoration`, `l10n` strings (`en` & `hi`), and introduces zero analyzer warnings or errors.
- [ ] **Build & test verification**:
  - Backend: `dotnet test` on affected test projects + `tests/Architecture.Tests/Architecture.Tests.csproj` (must pass with `TreatWarningsAsErrors=true`).
  - Flutter: `flutter analyze --no-fatal-infos` and `flutter test` where Flutter is available.
