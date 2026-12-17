# Vidyalaya: Project Standards & Architectural Rules

Welcome to the Vidyalaya repository. This is a multi-tenant School Management platform for Indian K-12 schools, featuring an **ASP.NET Core (.NET 10)** modular monolith backend and a **Flutter cross-platform client (Android & Windows Desktop)**.

---

## 1. Architectural Decisions (ADRs)

1. **ADR-1: Modular Monolith**: Single solution, single deployable container image. Serves both API and background worker roles configured via `App__Role=api|worker|all`.
2. **ADR-2: Module Independence**: Modules (`Identity`, `Tenancy`, `Records`, `Attendance`, `Academics`, `Messaging`, `Audit`, `Dashboard`) communicate **ONLY** via `Mod.Contracts` (interfaces, DTOs, integration events). No shared entities. Enforced in CI via `NetArchTest`.
3. **ADR-3: Lightweight CQRS**: Pure `ICommandHandler<TCommand, TResult>` and `IQueryHandler<TQuery, TResult>` with decorator pipeline (Logging -> Validation -> Auth -> Transaction -> Idempotency -> Audit). MediatR is strictly prohibited.
4. **ADR-4: Schema-per-Module PostgreSQL**: Single database, isolated PostgreSQL schemas per module (`identity`, `tenancy`, `records`, `attendance`, `academics`, `messaging`, `audit`, `platform`). Dedicated runtime role `school_app`.
5. **ADR-5: Transactional Outbox**: Events written to `platform.outbox` within the same database transaction. Polled by Hangfire every 2 seconds with `FOR UPDATE SKIP LOCKED`.
6. **ADR-6: UUIDv7 Primary Keys**: All entity IDs are time-ordered UUIDv7 generated via `Guid.CreateVersion7()`. Allows offline ID creation by clients without indexing performance penalties.
7. **ADR-7: Database Row-Level Security (RLS)**: Tenant isolation is enforced at the database level using `FORCE ROW LEVEL SECURITY`. Every tenant table must have `tenant_id` and use `platform.apply_tenant_rls(table_name)`. EF Core global query filters serve only as a secondary defense.
8. **ADR-8: OpenAPI as the Contract**: `openapi/v1.json` is generated and committed. Breaking changes are blocked in CI via `oasdiff`. The Flutter client in `packages/api_client` is auto-generated from this contract.
9. **ADR-9: Flutter Client Architecture**: Single codebase for Android and Windows. State managed with **Riverpod** (`riverpod_generator`), routing with **go_router**, local storage with **Drift + SQLCipher**, network via **dio**.
10. **ADR-10: Self-Hosted on Proxmox VE (Container-First)**: Primary deployment target is a self-hosted **Proxmox Virtual Environment (PVE)** running a dedicated Debian/Ubuntu VM or LXC with Docker Compose (PostgreSQL 16, MinIO, Caddy reverse proxy, and Vidyalaya containers). Cloud deployment (AWS/Azure/GCP) is an optional future upgrade path with 100% container portability.
11. **ADR-11: QuestPDF for Report Cards**: QuestPDF renderer with embedded Noto Sans and Noto Sans Devanagari fonts for accurate Hindi rendering.

---

## 2. Backend Layering Rules

Each module follows clean architecture layering:
- `Mod.Domain`: Entities, value objects, domain events. **No dependencies on EF Core or ASP.NET**.
- `Mod.Contracts`: Public interfaces, DTOs, and integration events. Consumed by other modules.
- `Mod.Application`: Command & query handlers, validators, domain ports.
- `Mod.Infrastructure`: DbContext, EF configurations, schema migrations, external adapters.
- `Mod.Api`: Minimal API route mappings and authorization policies.

---

## 3. Database & Multi-Tenancy Rules

- **Database Roles**:
  - `school_owner`: DDL migrations only.
  - `school_app`: Runtime API & worker role. DML only; no `BYPASSRLS`.
  - `school_admin_bypass`: Platform SuperAdmin & Outbox poller. Every invocation must write an audit row.
- **Tenant Context**:
  - Injected via `TenantTransactionInterceptor` running `SELECT set_config('app.tenant_id', @tenant, true)` per transaction.
  - When unset, `current_setting('app.tenant_id', true)` returns `NULL`, causing queries on RLS tables to fail closed (0 rows returned).
- **Database Migrations (`db/migrations/`)**:
  - Production deployments apply numbered SQL migrations from `db/migrations/NNNN_<description>.sql` automatically via `infra/server/migrate.sh` (tracked in `platform.schema_migrations`) before `api` and `worker` start.
  - Whenever a feature adds or modifies any database table, column, index, or RLS policy, **always** add a new idempotent `db/migrations/NNNN_<description>.sql` migration script (owned by `school_owner`, with `GRANT`s to `school_app, school_admin_bypass` and RLS `tenant_isolation` policy for tenant tables) AND keep `DatabaseInitializer.cs` in sync.
- **Audit & Timestamps**:
  - Every tenant entity has `id` (UUIDv7), `tenant_id`, `created_at`, `updated_at`, `created_by`, `row_version` (`xmin`).
  - School facts (attendance entries, marks history, audit logs) are append-only / superseded, **never deleted**.

---

## 4. Flutter Client & Offline-First Rules

- Classroom operations (attendance, marks entry) must **never block** on internet availability.
- Offline writes are recorded in local Drift DB with an `op_id` (UUIDv7) and marked with an unsynced status.
- Sync engine runs background two-way synchronization via `/sync/push` and `/sync/pull`.
- Android builds must operate smoothly on low-end hardware (2 GB RAM budget).
- UI supports English and Hindi (Devanagari script) with complete localization coverage.

---

## 5. Definition of Done (DoD)

- Code builds cleanly with no compiler warnings (`TreatWarningsAsErrors=true`).
- Unit and integration tests written for all acceptance criteria.
- Architecture tests (`NetArchTest`) pass with 0 boundary violations.
- RLS leak test verifies zero cross-tenant data leakage.
- OpenAPI contract updated without unapproved breaking changes.
- Zero PII (passwords, OTPs, mobile numbers, child details) logged in plain text.

---

## 6. Senior Engineering, Design Patterns & No-Refactoring Policy

- **No Unsolicited Refactoring**: Refactoring existing working code is **strictly not allowed** unless explicitly requested by the user. Keep all edits strictly scoped to the task; preserve existing class structures, naming, comments, and unrelated modules.
- **Senior Coding Practices**:
  - Write cohesive, single-purpose classes and small methods with shallow nesting and early returns.
  - Validate inputs explicitly (`FluentValidation` for commands, `ArgumentNullException.ThrowIfNull` / guard clauses), return `Result<T>`/`Error` for domain/application failures, propagate `CancellationToken`, and avoid duplicating logic within newly written code.
  - Never call `.Value` on nullable `_tenantContext.TenantId` inside EF Core `HasQueryFilter` expressions (use `e.TenantId == _tenantContext.TenantId` so unset contexts fail closed without throwing).
  - Respect `TreatWarningsAsErrors=true` and `EnforceCodeStyleInBuild=true` on backend, and `flutter analyze --no-fatal-infos` (zero warnings/errors) on Flutter.
- **Design Patterns by Scenario** (apply only where they fit the scenario; do not over-engineer):
  - **Domain Invariants**: Rich domain entities with private setters, factory `Create(...)` methods, and domain exceptions/results in `Mod.Domain`.
  - **Use Cases & Cross-Cutting**: Pure `ICommandHandler<,>` / `IQueryHandler<,>` + `FluentValidation` + `IIdempotentCommand<,>` (no MediatR).
  - **External Services & Cross-Module**: Ports in `Mod.Application`, adapters in `Mod.Infrastructure`, and DTOs/interfaces/integration events in `Mod.Contracts`.
  - **Extensible Variants** (e.g., gateways, report formats, fee/grading rules, import types): Strategy / Factory / Registry mappings instead of sprawling `if/else` or `switch` chains.
  - **Async Side Effects**: Transactional Outbox (`IOutboxWriter`) rather than in-request blocking external calls.
  - **Flutter Client**: Feature-first structure, Riverpod state, `Drift` offline-first queue with UUIDv7 `op_id`, `design_system` tokens (`AppColors`, `AppTypography`), and `l10n` (`en`/`hi`).
- **Guardian Skill & Agent**: Activate `.agents/skills/senior-code-guardian/SKILL.md` or invoke the `senior-code-guardian` subagent for design-pattern selection, architecture compliance checks, and pre-completion review of new code.

---

## 7. Play Store Release Reminder (PRs to `main`)

- Whenever the user asks to create a PR for `main` (especially when `apps/school_app` or `packages/` changed), **remind them**:
  1. Bump `version:` (`<versionName>+<versionCode>`, incrementing the `+N` build number) in `apps/school_app/pubspec.yaml` before merging if this will be a new Play Store release.
  2. After merging to `main`, create and push a matching `v*` tag (e.g., `git tag v1.0.1 && git push origin v1.0.1`) so `.github/workflows/flutter.yml` builds and publishes the signed `app-release.aab` on GitHub Releases.
  3. Download `app-release.aab` from the GitHub Release and upload it to Google Play Console (Internal testing / Production).
