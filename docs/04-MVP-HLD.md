# School Management App: MVP HLD

2026-10-28 · Mohit Kumar

## 1. Overview and key decisions

This HLD defines how to build the MVP of a production-grade, multi-tenant School Management platform for Indian K-12 schools: an ASP.NET Core modular monolith on PostgreSQL, and one Flutter codebase delivering an Android app (teachers, parents, students) and a Windows desktop app (admin, staff). It is written so that separate development agents can each pick up a work package (Section 11) and build against agreed contracts without reading the whole document.

**MVP scope covered:** tenancy and school onboarding with CSV import; identity and role-based access (Admin, Teacher, Parent, Student, Platform SuperAdmin); attendance (daily and period-wise, offline, parent absence alerts, cut-off and audited edits, reports); student records and guardian linking; exams and marks with a draft, submitted, approved, published workflow and report card PDFs; reminders, announcements and circulars with push and SMS fallback; admin dashboard; audit log; consent records.

**Assumptions:** academic year runs April to March; peak load is 8:00 to 9:30 IST; an average school has about 1,000 students and 2,000 guardians; one database serves all tenants; a tenant is a school (a nullable `organization_id` is reserved for chains but unused in the MVP); target scale is 500 schools and 500,000 users; all data stays in India.

### 1.1 Architecture principles

1. **Tenant isolation is enforced by the database, not only by code.** Every tenant table has forced row-level security that fails closed.
2. **One owner per module.** Each module owns its schema, DbContext, migrations and API; others use only its `Contracts` project.
3. **Contract first.** OpenAPI (`openapi/v1.json`) is committed and gated in CI; clients are generated from it.
4. **Offline-first for classroom writes.** Attendance and marks entry never block on the network; every write is idempotent.
5. **At-least-once everywhere, exactly-once effects.** Outbox, retries and idempotency keys instead of distributed transactions.
6. **Boring technology, cheap to run.** One deployable, one database, no broker in the MVP, with a documented scale-up path.
7. **Children's data by default minimal.** No PII in tokens, logs, push or SMS text; sensitive fields encrypted; every sensitive write audited.
8. **Everything automated.** Build, test, migrate, deploy and infra are code, so agents and humans get the same result.

### 1.2 Architecture decision records

| ID | Decision | Rationale | Rejected alternative |
| --- | --- | --- | --- |
| ADR-1 | Modular monolith: one solution, one deployable, API and worker roles from the same image (`Host.Api`, `Host.Worker`) | Right size for the team and cost; clean extraction path later | Microservices (ops cost, distributed transactions) |
| ADR-2 | Modules talk only through `Mod.Contracts` (interfaces, DTOs, integration events); boundaries enforced by NetArchTest in CI | Prevents a big ball of mud when many agents work in parallel | Shared "Common" entities |
| ADR-3 | Lightweight CQRS with plain `ICommandHandler<TCommand,TResult>` and `IQueryHandler<TQuery,TResult>` plus a decorator pipeline; no MediatR | MediatR is commercial from v13; plain handlers are explicit and easy for agents to generate | MediatR, full event sourcing |
| ADR-4 | One PostgreSQL database, one schema per module, one DbContext and migrations history per module, runtime role `school_app` | Cheap, allows cross-module transactions where needed | Database per module; schema per tenant (500 schemas, migration pain) |
| ADR-5 | Transactional outbox (`platform.outbox`) polled by Hangfire every 2 seconds with `FOR UPDATE SKIP LOCKED` | Reliable events without a broker | Message broker in MVP (scale-up: Azure Service Bus behind `IEventPublisher`) |
| ADR-6 | UUIDv7 primary keys via `Guid.CreateVersion7()` | Time-ordered, index friendly, clients can create IDs offline | bigint identity (no offline creation), random UUIDv4 (index bloat) |
| ADR-7 | Shared-schema multi-tenancy: `tenant_id` on every tenant table, FORCE RLS as primary guard, EF global query filters as second layer | Cheapest onboarding path; protection survives application bugs | Schema or database per tenant |
| ADR-8 | OpenAPI is the contract; Microsoft.AspNetCore.OpenApi generates it; oasdiff blocks breaking changes; Dart client generated | Parallel agent work against a stable surface | gRPC (weak Flutter and Windows tooling), GraphQL |
| ADR-9 | Flutter with Riverpod, go_router, Drift and dio | Single codebase for Android and Windows; consistent patterns | Bloc, GetX, MAUI |
| ADR-10 | Self-hosted on Proxmox VE (Container-first): Primary deployment runs on a Proxmox VE host inside a dedicated Debian/Ubuntu VM or LXC via Docker Compose; cloud deployment is an optional future upgrade | Zero cloud bills, full data sovereignty on local hardware, instant disaster recovery via Proxmox VM snapshots | Managed cloud lock-in, vendor serverless |
| ADR-11 | QuestPDF for report cards, rendered by a Hangfire job and stored in blob storage; Noto Sans and Noto Sans Devanagari embedded | Light on small instances; correct Hindi rendering | Headless Chromium HTML to PDF |

## 2. Architecture views

### 2.1 System context and containers

Two Flutter clients call one versioned REST API. The same container image runs in two roles: `api` serves HTTP and `worker` runs Hangfire jobs, so the worker can be scaled or split by a configuration flag (`App__Role=api|worker|all`). PostgreSQL holds all tenants' data; blob storage holds files; external services are limited to push, SMS, secrets and telemetry.

> Diagram: containers and external services · 2 clients, 1 image in 2 roles, 2 data stores, 4 external

```mermaid
flowchart TB
  %% One container image runs as API and worker over one database
  android["Android app<br/>Teachers, parents, students"]
  windows["Windows app<br/>Admin and staff desktops"]
  subgraph image["One container image, two roles (App__Role)"]
    api["Host.Api<br/>REST /api/v1, JWT, rate limits, OpenAPI contract"]
    worker["Host.Worker<br/>Hangfire queues, outbox poller, report PDFs, imports"]
  end
  pg[("PostgreSQL<br/>Schema per module,<br/>forced row-level security")]
  blob[("Blob storage<br/>Report cards, photos,<br/>import files")]
  fcm["FCM push<br/>Android notifications"]
  sms["SMS gateway<br/>DLT templates, receipts"]
  kv["Key Vault<br/>Secrets and field keys"]
  ai["App Insights<br/>Logs, traces, metrics"]
  android --> image
  windows --> image
  image --> pg
  image --> blob
  worker --> fcm
  worker --> sms
  image --> kv
  image --> ai
  classDef main fill:#e8f0fe,stroke:#1a73e8,stroke-width:2px
  classDef ext stroke-dasharray: 4 4
  class pg main
  class fcm,sms,kv,ai ext
```

PostgreSQL (highlighted) is the single source of truth for every school; the worker role calls FCM and the SMS gateway.

### 2.2 Absence alert flow

The 5-minute absence alert is the most time-critical path and drives the queue, retry and fallback design. The drawing below is the reference for the Attendance and Messaging work packages.

> Diagram: absence alert flow · 8 steps, 1 check

```mermaid
flowchart LR
  %% SMS is sent only if the push is not acknowledged within three minutes
  s1["1. Submit<br/>Teacher marks absent;<br/>synced if offline"]
  s2["2. Outbox event<br/>Written in the same<br/>transaction as entries"]
  s3["3. Critical queue<br/>Hangfire claims rows<br/>with SKIP LOCKED"]
  s4["4. FCM push<br/>One per guardian,<br/>deduped per student-day"]
  s5["5. App ack<br/>Client confirms<br/>delivery or read"]
  s6{"6. T+3 min check<br/>Delivered or read?"}
  s7["7. SMS fallback<br/>DLT template via<br/>the SMS gateway"]
  s8["8. Receipts<br/>Gateway callback<br/>updates the delivery"]
  stop["Stop<br/>No SMS sent"]
  s1 --> s2 --> s3 --> s4 --> s5 --> s6
  s6 -- no --> s7 --> s8
  s6 -- yes --> stop
  classDef check fill:#e8f0fe,stroke:#1a73e8,stroke-width:2px
  class s6 check
```

The check at step 6 is a delayed Hangfire job scheduled at push time; the SLA leaves about two minutes for the SMS after it fires.

## 3. Technology stack and versions

Versions marked "pin" mean: use the latest stable release at project start, then lock it in `Directory.Packages.props` (backend, central package management) or `pubspec.lock` (Flutter) and update through scheduled dependency PRs. MediatR is not used (ADR-3).

### 3.1 Backend

| Concern | Choice | Version | Notes |
| --- | --- | --- | --- |
| Runtime and language | .NET, C# | .NET 10 LTS, C# 14 | Nullable enabled, warnings as errors |
| Web | ASP.NET Core Minimal APIs with endpoint groups per module | .NET 10 | Built-in rate limiter, ProblemDetails, OpenAPI (`Microsoft.AspNetCore.OpenApi`) |
| ORM | EF Core with `Npgsql.EntityFrameworkCore.PostgreSQL` | EF Core 10, pin Npgsql | One DbContext per module; Dapper allowed for heavy read queries |
| Database | PostgreSQL | 16 or newer | Extensions: `citext`, `pgcrypto`; `pg_partman` if the host allows, else a Hangfire partition job |
| Jobs | Hangfire with `Hangfire.PostgreSql` | pin | Queues `critical`, `default`, `bulk`; dashboard only for SuperAdmin |
| Validation | FluentValidation | pin | Run in the command pipeline decorator |
| Mapping | Hand-written mappers or Mapperly (source generator) | pin | No reflection-based AutoMapper |
| Auth | `Microsoft.AspNetCore.Authentication.JwtBearer`, ES256 signing keys | .NET 10 | Argon2id hashing via `Konscious.Security.Cryptography.Argon2` or `Isopoh.Cryptography.Argon2` |
| Push | `FirebaseAdmin` (FCM HTTP v1, `SendEachAsync`) | pin | Behind `IPushGateway` |
| SMS | Provider SDK or HTTP client behind `ISmsGateway` | n/a | Second provider pluggable |
| PDF | QuestPDF (Community licence, verify terms at adoption) | pin | Noto Sans and Noto Sans Devanagari embedded |
| Blob | `Azure.Storage.Blobs` behind `IFileStore` | pin | S3-compatible implementation possible |
| Field encryption | `IFieldProtector` over AES-GCM, data keys wrapped by Key Vault | n/a | `Azure.Security.KeyVault.Keys` |
| Logging | Serilog with JSON sink | pin | Mask mobile numbers, never log tokens |
| Telemetry | OpenTelemetry SDK, Azure Monitor exporter | pin | Metrics list in Section 10 |
| Testing | xUnit, FluentAssertions or Shouldly, Testcontainers for .NET, NetArchTest, Bogus | pin | Integration tests use the real migrations and the `school_app` role |
| Quality | `dotnet format`, Roslyn analyzers, CodeQL, `dotnet list package --vulnerable` | n/a | CI gates |

### 3.2 Clients

| Concern | Choice | Version | Notes |
| --- | --- | --- | --- |
| Framework | Flutter, Dart | Flutter stable channel (pin), Dart 3.x | Android 8.0+ (API 26) and Windows 10/11 x64 |
| State and DI | Riverpod with `riverpod_generator` | pin | `AsyncNotifier` per screen |
| Routing | `go_router` with typed routes | pin | Role-based redirects, notification deep links |
| Local DB | Drift on SQLite, encrypted with SQLCipher (`sqlcipher_flutter_libs`) | pin | Key in `flutter_secure_storage` (Windows: DPAPI) |
| HTTP | `dio` with interceptors for auth refresh, retry, compression | pin | Generated client in `packages/api_client` |
| API client generation | `openapi-generator` (dart-dio) or `swagger_parser` | pin | Regenerated in CI on spec change |
| Push | `firebase_messaging`, `flutter_local_notifications` | pin | Android only; Windows uses in-app refresh |
| Background sync | `workmanager` (Android) | pin | Plus foreground and connectivity triggers |
| i18n | `flutter_localizations`, `intl`, ARB files | Flutter SDK | English and Hindi |
| Other | `freezed`, `json_serializable`, `file_picker`, `cached_network_image`, `flutter_secure_storage` | pin |  |
| Testing | `flutter_test`, `integration_test`, `golden_toolkit` or `alchemist`, Prism mock server | pin | Goldens in English and Hindi at text scale 1.0 and 1.3 |
| Packaging | Android App Bundle with ABI splits; Windows MSIX | n/a | Code signing needed for Windows distribution |

### 3.3 Platform and tooling

| Concern | Choice | Notes |
| --- | --- | --- |
| Source control and CI | GitHub, GitHub Actions with OIDC to the cloud | Branch protection, required checks |
| Container | Docker, one multi-stage image for API and worker | Registry: GitHub Container Registry to start |
| IaC | Bicep (Azure) | Terraform acceptable; keep modules small |
| Contract tooling | `oasdiff` for breaking-change checks, Prism for mocks | Gate in PR pipeline |
| Local dev | Docker Compose: PostgreSQL, Azurite, MailHog-style fake mail, stub FCM and SMS | One command start: `make dev` or `./dev.ps1` |

## 4. Repository and solution structure

One mono-repo holds backend, Flutter apps, contracts, database scripts and infrastructure, so agents share one source of truth and one CI.

```text
school-platform/
  openapi/v1.json                    committed contract (generated, diff-gated)
  db/
    migrations/0000_roles_and_rls_helpers.sql   roles, schemas, apply_tenant_rls()
    seed/                            two-tenant seed data for tests
  src/
    SharedKernel/                    Result<T>, Error, ITenantContext, ISystemScope, handler pipeline,
                                     outbox, idempotency, IClock, IFieldProtector, base entities
    Host.Api/                        Program.cs, endpoint registration, auth, rate limits, OpenAPI
    Host.Worker/                     same composition root, App__Role=worker (Hangfire server)
    Modules/
      Identity/    Identity.Domain | .Application | .Infrastructure | .Contracts | .Api
      Tenancy/     Tenancy.*        school, academic year, classes, sections, subjects, imports
      Records/     Records.*        students, guardians, staff, assignments, sensitive data, consents
      Attendance/  Attendance.*     sessions, entries, audit, reports, sync endpoints
      Academics/   Academics.*      exams, mark sheets, marks, report cards
      Messaging/   Messaging.*      notifications, deliveries, templates, gateways, budgets
      Audit/       Audit.*          audit log writer and query
      Dashboard/   Dashboard.*      admin and platform read models
  tests/
    Architecture.Tests/              NetArchTest rules
    Integration.Tests/               Testcontainers, RLS leak suite, API tests per module
    Load.Tests/                      k6 scripts
  apps/
    school_app/                      Flutter app (Android + Windows), flavors dev, stg, prod
  packages/
    api_client/                      generated, never hand-edited
    core/  design_system/  sync_engine/  l10n/
  infra/                             Bicep modules, environment parameter files
  .github/workflows/                 pr.yml, main.yml, flutter.yml, infra.yml
  docs/                              ADRs, runbooks, sync protocol, DLT template catalogue
```

### 4.1 Layering rules (per module)

| Project | May reference | Contains |
| --- | --- | --- |
| `Mod.Domain` | SharedKernel only | Aggregates, entities, value objects, domain events; no EF, no ASP.NET |
| `Mod.Application` | Mod.Domain, Mod.Contracts, other modules' Contracts | Commands, queries, handlers, validators, ports (`IRepository`-style interfaces) |
| `Mod.Infrastructure` | Mod.Application, Mod.Domain | DbContext, EF configurations, migrations, adapters |
| `Mod.Contracts` | SharedKernel only | Public interfaces, DTOs, integration events consumed by other modules |
| `Mod.Api` | Mod.Application | Endpoint groups, request and response models, authorization policies |

Architecture tests fail the build on: Domain referencing EF Core or ASP.NET; any reference to another module's non-Contracts projects; Api code touching a DbContext; use of `ISystemScope` outside the whitelist (platform endpoints and the outbox poller).

### 4.2 Conventions

- **Naming:** namespaces `School.<Module>.<Layer>`; commands `VerbNounCommand`, queries `GetNounQuery`, handlers `VerbNounHandler`; endpoints plural kebab-case; JSON camelCase.
- **Handlers:** one class per use case implementing `ICommandHandler<TCommand,TResult>` or `IQueryHandler<TQuery,TResult>`; registered by assembly scan; pipeline decorators run in this order: logging, validation, authorization, transaction (sets tenant), idempotency, audit.
- **Results:** handlers return `Result<T>` with typed `Error` (stable `Code`, `Type`, message key); the API maps errors to RFC 7807 problem details. Exceptions are for bugs only.
- **Entities:** every tenant table has `id` (UUIDv7), `tenant_id`, `created_at`, `updated_at`, `created_by`, `row_version`; soft delete only for students, staff and guardians.
- **Time:** UTC `timestamptz` in storage; school-local dates as `date`; inject `IClock` and `TimeProvider`, never call `DateTime.UtcNow`.
- **Configuration:** `appsettings.json` plus environment variables with `__` separators; secrets only from Key Vault or local user secrets. Key settings are listed below.
- **Branching and commits:** trunk-based with short-lived branches; Conventional Commits; PRs need green CI, one review and an unchanged or intentionally changed `openapi/v1.json`.
- **Definition of ready for a module:** its `Contracts` project, OpenAPI fragment and migration are merged before handlers are implemented.

### 4.3 Configuration keys

| Key (env var) | Purpose |
| --- | --- |
| `App__Role` | `api`, `worker` or `all` (default `all` locally) |
| `ConnectionStrings__Default` | PostgreSQL connection for role `school_app` |
| `ConnectionStrings__SystemScope` | Connection for role `school_admin_bypass` (platform and outbox only) |
| `Jwt__Issuer`, `Jwt__Audience`, `Jwt__SigningKeyUri` | Token validation and signing key reference |
| `Jwt__AccessTokenMinutes` (15), `Auth__RefreshTokenDays` (90 mobile) | Token lifetimes |
| `Otp__Length` (6), `Otp__TtlSeconds` (300), `Otp__MaxVerifyAttempts` (5) | OTP policy |
| `Fcm__ProjectId`, `Fcm__CredentialUri` | Push |
| `Sms__Provider`, `Sms__ApiKeyUri`, `Sms__SenderId`, `Sms__OtpTemplateId` | SMS gateway |
| `Storage__Account`, `Storage__ReportCardContainer` | Blob storage |
| `Hangfire__Queues__Critical__Workers` etc. | Worker weights per queue |
| `Outbox__PollSeconds` (2), `Outbox__BatchSize` | Outbox poller |
| `Features__*` | Feature flags per environment |

## 5. Backend design

### 5.1 Multi-tenancy with PostgreSQL row-level security

Database roles (created in `db/migrations/0000_roles_and_rls_helpers.sql`):

| Role | Purpose | Rights |
| --- | --- | --- |
| `school_owner` | Owns schemas; used only by the deploy step to run migrations | DDL |
| `school_app` | Runtime role for API and worker | DML only; not superuser; no `BYPASSRLS`; INSERT and SELECT only on audit tables |
| `school_admin_bypass` | Platform SuperAdmin context and outbox poller | `BYPASSRLS`; every use writes an audit row |

Policy applied to every tenant table by the helper `SELECT platform.apply_tenant_rls('attendance.attendance_entry');`:

```sql
ALTER TABLE attendance.attendance_entry ENABLE ROW LEVEL SECURITY;
ALTER TABLE attendance.attendance_entry FORCE ROW LEVEL SECURITY;
CREATE POLICY tenant_isolation ON attendance.attendance_entry
  USING      (tenant_id = current_setting('app.tenant_id', true)::uuid)
  WITH CHECK (tenant_id = current_setting('app.tenant_id', true)::uuid);
```

With the setting unset, `current_setting(..., true)` returns NULL and no rows match, so the policy fails closed.

**Setting the tenant.** A `TenantTransactionInterceptor` (EF Core `DbTransactionInterceptor`) runs `SELECT set_config('app.tenant_id', @tenant, true)` at the start of every transaction (transaction-local, equal to `SET LOCAL`). Every handler runs inside an explicit transaction through the pipeline decorator, including reads. The interceptor throws if no tenant is resolved and no `ISystemScope` is active. Never use session-level `SET`, because poolers (PgBouncer, Supabase, Neon) reuse connections. Set `Maximum Pool Size` to 20 to 30 per instance.

**Tenant resolution.** `ITenantContext.TenantId` comes from the JWT claim `sid`. The client may send `X-School-Id` only to pick between memberships, and the server checks it against the token. A user with memberships in several schools holds one token per school at a time (`POST /auth/switch-school`).

**Second layer.** An EF convention adds `HasQueryFilter(e => e.TenantId == tenant.Id)` to every `ITenantOwned` entity, and `SaveChanges` stamps and verifies `TenantId`. Filters do not protect raw SQL; RLS remains the source of truth.

**Bypass.** Jobs for one tenant carry `tenantId` as an argument and a Hangfire filter restores `ITenantContext` before the handler runs. Cross-tenant work uses `ISystemScope.Begin(reason)`, which opens a connection with `school_admin_bypass` and writes an audit row; an architecture test whitelists the callers. SuperAdmin endpoints under `/platform/*` read tenancy tables and aggregates only; impersonating a school needs a time-boxed token with a reason, and is audited.

**Tables without `tenant_id` policy.** `identity.user`, `identity.otp_challenge` and `tenancy.school` use explicit policies (membership-based for `school`; identity-module queries only for `user`).

**CI leak tests.** Testcontainers PostgreSQL with real migrations and the `school_app` role: (1) enumerate `information_schema` and assert every table with `tenant_id` has RLS enabled, forced, and a policy; (2) seed two tenants, then attempt SELECT, INSERT, UPDATE and DELETE against the other tenant's rows on every table and expect zero rows or failure; (3) with no tenant set, every table returns zero rows; (4) API tests using tenant A's token against tenant B's IDs must return 404, never 403.

### 5.2 Request pipeline

1. Middleware: correlation id and `traceparent`, forwarded-headers, exception to problem details, rate limiter, authentication, tenant resolution, authorization.
2. Endpoint maps the request to a command or query and calls its handler.
3. Decorators: logging, FluentValidation, permission and resource check, transaction with tenant setting, idempotency (`Idempotency-Key` header, results stored 24 hours), audit.
4. Handler works on aggregates, raises domain events; events are written to `platform.outbox` in the same transaction.
5. Result maps to HTTP: success to 200, 201 or 204; errors to RFC 7807 with a stable `code`.

### 5.3 Identity and authorization

- **Identity model.** `identity.user` is global (mobile unique, email unique, nullable password hash). `identity.membership(user_id, tenant_id, role, status, staff_id, student_id, guardian_id)` links a user to a school. A SuperAdmin is a flag on the user with no membership. A parent with children in two schools has one user and two memberships.
- **Access token.** 15 minutes, ES256, claims `sub`, `sid` (school), `role`, `mid` (membership), `dev` (device session), `ver` (permission version). No PII. A parent's child list is looked up per request through the Records contract and cached 60 seconds.
- **Refresh tokens.** Opaque 256-bit values stored hashed in `identity.device_session` with a `family_id`; rotated on every use; reuse of a rotated token revokes the family; a 10-second grace window makes retries safe; sliding expiry of 30 days (90 days on mobile). Changing a role or membership bumps `ver`, forcing a refresh.
- **OTP (parents, students).** `POST /auth/otp/request` then `/auth/otp/verify`. Six digits, stored as HMAC-SHA256 with per-row salt, 5-minute TTL, 5 verify attempts. Limits: 3 sends per mobile per 15 minutes, 10 per hour, 20 per IP per hour, 60-second resend cooldown, daily cap, a global circuit breaker, `+91` numbers only, identical responses for unknown numbers. OTP SMS uses the highest priority queue and its own DLT template.
- **Staff login.** Email and password (Argon2id), lockout with backoff, password reset by single-use emailed token. TOTP for Admin and SuperAdmin is post-MVP; keep the schema column.
- **Authorization.** Policy-based with permission strings (for example `attendance.mark`, `marks.approve`) mapped from roles in code; resource checks: a teacher reaches only sections from `teaching_assignment`, a parent only linked children, a student only self.

| Permission | Admin | Teacher | Parent | Student | SuperAdmin |
| --- | --- | --- | --- | --- | --- |
| `school.manage`, `import.run` | yes | no | no | no | yes (platform) |
| `students.read` | all | assigned sections | linked children | self | no |
| `students.write` | yes | no | no | no | no |
| `attendance.mark` | yes (with reason) | assigned, before cut-off | no | no | no |
| `attendance.read` | all | assigned | linked children | self | no |
| `marks.enter` | yes | assigned subjects | no | no | no |
| `marks.approve`, `marks.publish` | yes | class teacher approves | no | no | no |
| `reportcards.read` | all | assigned | linked children | self | no |
| `notifications.send` | all audiences | assigned sections | no | no | no |
| `inbox.read` | yes | yes | yes | yes | no |
| `audit.read`, `dashboard.read` | yes | no | no | no | aggregates |
| `platform.*` | no | no | no | no | yes |

### 5.4 Notification pipeline (outbox)

- **Tables.** `messaging.notification` (the logical message: type, priority, payload, audience spec, schedule, status), `messaging.delivery` (one row per recipient and channel: status, attempt, `next_attempt_at`, `provider_msg_id`, unique `dedupe_key`, sent, delivered, read, `error_code`; monthly partitions), `messaging.sms_ledger` (month, credits used, cap), `messaging.template` (DLT template id, language).
- **Idempotency.** `dedupe_key = hash(notification_id, recipient, channel)`; insert with `ON CONFLICT DO NOTHING`. Absence alerts use `att:{student}:{date}:{period|day}`.
- **Fan-out.** An event or schedule triggers the fan-out job; the audience resolver expands school, class, section, role or individual targets in pages of 1,000 into `delivery` rows; dispatch jobs claim rows in batches of 500 with `FOR UPDATE SKIP LOCKED` and call FCM with `SendEachAsync` in batches of 500.
- **Queues.** `critical` (OTP, absence alerts), `default`, `bulk` (circulars, scheduled). Worker weights 8, 4, 2 by default. Bulk fan-out checks critical queue depth and yields.
- **Push then SMS.** Absence alert: push immediately and schedule a check at T+3 minutes; if not delivered or read, send SMS. Guardians with no active token go straight to SMS. Circulars fall back to SMS after 30 minutes unread only when `sms_fallback` is true and budget allows. FCM confirms only acceptance, so the client calls `POST /deliveries/{id}/ack` on receipt.
- **Retries.** Exponential backoff 30 s, 2 min, 10 min, 30 min, 2 h (5 attempts), then `dead` with `error_code`, visible on the admin dashboard. `UNREGISTERED` FCM tokens are removed at once.
- **SMS budget.** Before each SMS: `UPDATE messaging.sms_ledger SET credits_used = credits_used + @n WHERE tenant_id = @t AND month = @m AND credits_used + @n <= credits_cap`. OTP and critical alerts draw on a reserved allowance. Admin is alerted at 80 percent.
- **Receipts.** `POST /webhooks/sms/{provider}` (signature or IP allow-list) updates deliveries. `ISmsGateway` exposes `SendAsync(templateId, variables, to)` and `ParseDlr`.
- **Content rules.** SMS only through DLT-registered templates with variables; push and SMS never carry marks, medical data or full names beyond what a template allows.

## 6. Data design

### 6.1 Conventions

- One PostgreSQL database, one schema per module: `identity`, `tenancy`, `records`, `attendance`, `academics`, `messaging`, `audit`, `platform`. No cross-schema foreign keys except to `tenancy.school(id)` and `identity.user(id)`.
- Every table: `id uuid` (UUIDv7), `tenant_id uuid`, `created_at`, `updated_at`, `created_by`, `row_version` (`xmin` mapped as concurrency token), and `deleted_at` where soft-deleted. Facts (attendance, marks, audit) are superseded, never deleted.
- `timestamptz` in UTC; school-local calendar dates as `date`. Every index starts with `tenant_id`.
- Sync tables carry `sync_seq bigint` from a sequence, used for pull cursors instead of `updated_at` (avoids commit-order gaps).
- Migrations: EF Core migrations per module, history table `<schema>.__ef_migrations`; partitioning, RLS and roles are raw SQL migrations. Expand then contract, so app and database never need lock-step deploys. Migrations run as `school_owner` in the deploy job only.

### 6.2 Tables by module

| Schema | Table | Key columns and notes |
| --- | --- | --- |
| tenancy | `school` | id, name, board, timezone, languages, plan, status, `organization_id` (reserved) |
| tenancy | `school_settings` | attendance mode (daily or period), cut-off time, grading scheme, SMS cap, SMS fallback flag |
| tenancy | `academic_year`, `term` | start, end, `is_current` (one current year per school) |
| tenancy | `class`, `section`, `subject` | class name, section label, subject code; unique per school and year |
| tenancy | `import_job`, `import_row_error` | file key, status, counts, per-row errors for dry-run reports |
| identity | `user` | mobile_e164 (unique, nullable), email citext (unique, nullable), password_hash, status, is_super_admin |
| identity | `membership` | user_id, tenant_id, role, status, staff_id, student_id, guardian_id |
| identity | `device_session` | refresh_hash, family_id, device_name, fcm_token, last_seen, revoked_at |
| identity | `otp_challenge` | mobile, code_hmac, salt, expires_at, attempts, ip, purpose |
| records | `student` | admission_no (unique per tenant), name, dob, gender, photo_key, status; soft delete |
| records | `student_enrollment` | student_id, year_id, section_id, roll_no, status; history across years |
| records | `guardian`, `student_guardian` | guardian: name, mobile, user_id (nullable); link: relationship, is_primary, consent_id |
| records | `staff`, `teaching_assignment` | assignment: section_id, subject_id, teacher_id, is_class_teacher |
| records | `student_sensitive` | blood group, medical notes, government id last 4 only; encrypted columns plus blind index |
| records | `consent_record` | user_id, student_id, purpose, notice_version, granted_at, withdrawn_at, evidence |
| attendance | `attendance_session` | section_id, date, period_no (null for daily), marked_by, submitted_at; unique (tenant, section, date, coalesce(period_no,0)) |
| attendance | `attendance_entry` | session_id, student_id, status (P, A, L, H), remark, row_version, sync_seq; partitioned by month on date |
| attendance | `attendance_audit` | entry_id, old, new, actor, reason, at; partitioned |
| attendance | `edit_request` | entry or session, requested_by, reason, status, decided_by (after cut-off) |
| academics | `exam`, `exam_subject`, `grade_scale` | term, max marks, weightage, status; grade bands |
| academics | `mark_sheet` | exam_subject_id, section_id, status (draft, submitted, approved, published), transition actors and timestamps |
| academics | `mark_entry`, `mark_entry_version` | current value; append-only history with `base_version` for optimistic concurrency |
| academics | `report_card` | student_id, exam or term, pdf_blob_key, version, published_at, first_read_at |
| messaging | `notification`, `delivery`, `template`, `sms_ledger` | as in Section 5.4; `delivery` partitioned monthly |
| audit | `audit_log` | at, actor_user_id, actor_role, action, entity_type, entity_id, ip, device, before_json, after_json, correlation_id; append-only, monthly partitions |
| platform | `outbox` | event type, payload, tenant_id, created_at, processed_at, attempts |
| platform | `processed_op`, `idempotency_key` | op_id or key, tenant_id, result_json, created_at (30 days and 24 hours retention) |
| platform | `file_object` | blob_key, owner, content_type, size, scan_status |

### 6.3 Indexes and partitioning

- `attendance_entry`: partition by month; indexes `(tenant_id, student_id, date)` and `(tenant_id, session_id)`; partition key is part of the primary key `(id, date)`. At full scale this table grows by roughly 110 million rows a year.
- `delivery`: monthly partitions; index `(tenant_id, status, next_attempt_at)` for the dispatcher and `(tenant_id, recipient_user_id, created_at)` for the inbox.
- `audit_log`: monthly partitions; index `(tenant_id, entity_type, entity_id, at)` and `(tenant_id, actor_user_id, at)`.
- `student`: unique `(tenant_id, admission_no)`; trigram or full-text index on name for search.
- A Hangfire job creates partitions two months ahead (or `pg_partman` where available); EF cannot create partitions, so these are raw SQL migrations.

### 6.4 Retention (defaults, configurable per school)

| Data | Retention |
| --- | --- |
| Academic records (attendance, marks, report cards) | Enrolment plus 7 years, then archive or delete |
| Audit log | 3 years (confirm with legal counsel) |
| Delivery logs | 12 months |
| OTP challenges | 24 hours |
| Idempotency and processed ops | 24 hours and 30 days |
| Backups | 35 days at production tier |

## 7. API catalogue

All paths are under `/api/v1`. This catalogue is the starting contract; each module work package commits its OpenAPI fragment before implementing handlers.

### 7.1 Conventions

| Topic | Rule |
| --- | --- |
| Versioning | URL path `/api/v1`; additive changes only within a version; `Sunset` header for deprecations; client sends `X-Client-Version`, server may answer 426 to force an upgrade |
| Format | Plural kebab-case resources, camelCase JSON, ISO-8601 dates, string enums, UUID identifiers |
| Errors | RFC 7807 `application/problem+json` with `type`, `title`, `status`, `detail`, `traceId`, stable `code` (for example `ATTENDANCE_CUTOFF_PASSED`) and `errors[]` for field validation; clients switch on `code` |
| Pagination | Keyset: `?cursor=&limit=` (default 50, max 200), envelope `{items, nextCursor}`; offset only for admin tables under 10,000 rows |
| Idempotency | `Idempotency-Key` header required on resource-creating POSTs outside sync; results stored 24 hours; sync operations use `op_id` |
| Concurrency | `ETag` and `If-Match` on mutable resources; 412 on mismatch |
| Rate limits | Per IP for anonymous endpoints, per user (300 requests a minute) and per tenant when authenticated; strict policy on `/auth/*`; 429 with `Retry-After` |
| Tracing | `traceparent` in and out; `X-Request-Id` echoed |
| Cross-tenant access | A resource owned by another school returns 404, never 403 |

Permissions in the tables use the names from Section 5.3. "Own" means the caller's resource (own children for a parent, self for a student, assigned sections for a teacher).

### 7.2 Auth and profile (Identity)

| Method | Path | Access | Summary and notes |
| --- | --- | --- | --- |
| POST | `/auth/otp/request` | anonymous | Body mobile, deviceId; always 202; rate limited; sends OTP SMS |
| POST | `/auth/otp/verify` | anonymous | Body mobile, code, device info; returns access and refresh tokens and memberships; generic failure on any mismatch |
| POST | `/auth/login` | anonymous | Staff email and password; lockout after repeated failures |
| POST | `/auth/refresh` | refresh token | Rotates refresh token; reuse revokes the family |
| POST | `/auth/switch-school` | authenticated | Body membership id; returns tokens scoped to that school |
| POST | `/auth/logout` | authenticated | Revokes the current device session |
| POST | `/auth/password/forgot`, `/auth/password/reset` | anonymous | Single-use emailed token |
| GET | `/me` | authenticated | Profile, memberships, permissions, linked children (parent) |
| PATCH | `/me` | authenticated | Language, notification preferences |
| GET, DELETE | `/me/devices`, `/me/devices/{id}` | authenticated | List and revoke device sessions |
| PUT | `/me/devices/current/push-token` | authenticated | Register or update the FCM token |
| GET, POST | `/me/consents`, `/consents` | parent | List and record consent for a purpose and notice version; withdrawal via `DELETE /consents/{id}` |

### 7.3 Platform and tenancy

| Method | Path | Access | Summary and notes |
| --- | --- | --- | --- |
| POST, GET | `/platform/schools` | SuperAdmin | Create school with first Admin; list schools with usage |
| GET, PATCH | `/platform/schools/{id}` | SuperAdmin | Plan, status, SMS cap, feature flags |
| POST | `/platform/schools/{id}/impersonate` | SuperAdmin | Time-boxed token with mandatory reason; audited |
| GET | `/schools/current` | any member | School profile and settings |
| PATCH | `/schools/current/settings` | `school.manage` | Cut-off time, attendance mode, grading scheme, SMS fallback |
| GET, POST, PATCH | `/academic-years`, `/terms` | `school.manage` (read: all) | Year and term setup; one current year |
| GET, POST, PATCH, DELETE | `/classes`, `/sections`, `/subjects` | `school.manage` (read: all) | Class structure; delete blocked when referenced |
| POST | `/imports` | `import.run` | Multipart CSV or Excel upload with `type` (students, guardians, staff, assignments); returns import job id |
| POST | `/imports/{id}/validate` | `import.run` | Dry run; produces row errors |
| POST | `/imports/{id}/commit` | `import.run` | Applies a validated import; idempotent |
| GET | `/imports/{id}`, `/imports/{id}/errors` | `import.run` | Status, counts, downloadable error report |
| GET | `/imports/templates/{type}` | `import.run` | CSV template download |

### 7.4 Records

| Method | Path | Access | Summary and notes |
| --- | --- | --- | --- |
| GET | `/students` | `students.read` | Filters: section, class, status, search; keyset pagination; scoped to caller |
| POST | `/students` | `students.write` | Create; unique admission number per school |
| GET, PATCH | `/students/{id}` | `students.read` or `.write` | Profile; sensitive fields returned only to Admin and class teacher |
| POST | `/students/{id}/transfer`, `/students/{id}/promote` | `students.write` | Archive with history, or move to next year and section |
| GET, POST, DELETE | `/students/{id}/guardians` | `students.write` | Link or unlink guardian with relationship and primary flag |
| GET, POST, PATCH | `/guardians`, `/guardians/{id}` | `students.write` | Guardian records; mobile change requires admin approval |
| GET, POST, PATCH | `/staff`, `/staff/{id}` | `school.manage` | Staff profiles and roles |
| GET, PUT | `/teaching-assignments` | `school.manage` | Section, subject, teacher, class-teacher flag |
| POST | `/students/{id}/photo` | `students.write` | Pre-signed upload then confirm |

### 7.5 Attendance

| Method | Path | Access | Summary and notes |
| --- | --- | --- | --- |
| GET | `/attendance/sessions?sectionId=&date=&period=` | `attendance.read` | Session with entries; roster joined for marking |
| PUT | `/attendance/sessions/{id}` | `attendance.mark` | Submit all entries; idempotent by `op_id`; rejects after cut-off with `ATTENDANCE_CUTOFF_PASSED` for teachers |
| PATCH | `/attendance/entries/{id}` | `attendance.mark` | Single correction with reason; audited; Admin may edit after cut-off |
| POST | `/attendance/edit-requests` | teacher | Request an edit after cut-off |
| GET, POST | `/attendance/edit-requests`, `/attendance/edit-requests/{id}/decision` | Admin | List and approve or reject |
| GET | `/attendance/students/{id}` | `attendance.read` | History and percentage for a student (own scope) |
| GET | `/attendance/reports/class`, `/attendance/reports/monthly`, `/attendance/reports/defaulters` | Admin, assigned teacher | Filters by section and period; `?format=csv` or `pdf` for export |
| GET | `/attendance/missing` | Admin | Sections that have not submitted today |
| POST | `/sync/push` | authenticated | Batch of client operations (max 100 ops, about 200 KB, gzip); per-op result `applied`, `duplicate`, `rejected(reason)` or `conflict(serverState)`; never all-or-nothing |
| GET | `/sync/pull?scope=&cursor=&limit=` | authenticated | Change feed by `sync_seq` cursor (max 500 rows, about 150 KB); scopes `roster`, `attendance`, `timetable`, `marks`, `inbox`; returns `full_resync` when the cursor is stale |

### 7.6 Academics

| Method | Path | Access | Summary and notes |
| --- | --- | --- | --- |
| GET, POST, PATCH | `/exams`, `/exams/{id}` | `school.manage` (read: all) | Exam setup with subjects, max marks, weightage |
| GET, PUT | `/grade-scales` | `school.manage` | Grade bands |
| GET | `/mark-sheets?examId=&sectionId=` | `marks.enter` | Sheet with students and current marks, status, version |
| PUT | `/mark-sheets/{id}/entries` | `marks.enter` | Bulk entry while draft; `base_version` per entry; `conflict` response with server value |
| POST | `/mark-sheets/{id}/import` | `marks.enter` | Excel upload into a draft sheet |
| POST | `/mark-sheets/{id}/submit` | `marks.enter` | Draft to submitted |
| POST | `/mark-sheets/{id}/approve`, `/reject`, `/publish`, `/reopen` | `marks.approve`, `marks.publish` | Workflow transitions; reopen requires Admin and a reason; publish locks and queues report cards and notifications |
| GET | `/students/{id}/results` | `reportcards.read` | Published marks and trend per subject |
| GET | `/report-cards?studentId=` | `reportcards.read` | List with metadata |
| GET | `/report-cards/{id}/download` | `reportcards.read` | Short-lived signed URL; marks first read time |
| POST | `/report-cards/regenerate` | Admin | Re-render after an approved correction |

### 7.7 Messaging and inbox

| Method | Path | Access | Summary and notes |
| --- | --- | --- | --- |
| POST | `/notifications` | `notifications.send` | Compose reminder, announcement or circular: audience spec (school, class, section, role, individuals), body, attachments, optional schedule, `smsFallback`; `Idempotency-Key` required |
| GET | `/notifications`, `/notifications/{id}` | sender or Admin | List with delivery statistics: sent, delivered, read, failed, SMS used |
| POST | `/notifications/{id}/resend-unread` | sender or Admin | Resend to recipients who have not read |
| DELETE | `/notifications/{id}` | sender or Admin | Cancel while still scheduled |
| GET, PUT | `/notifications/templates`, `/notifications/templates/{id}` | Admin | Quick-reply templates and DLT template mapping |
| GET | `/inbox` | authenticated | Notices addressed to the caller, keyset paged, with read state |
| POST | `/inbox/{id}/read` | authenticated | Marks read (read receipt) |
| POST | `/inbox/{id}/acknowledge` | parent | Yes or no response to a notice that asks for consent |
| POST | `/deliveries/{id}/ack` | authenticated | Client confirms push receipt (delivery ack) |
| POST | `/webhooks/sms/{provider}` | provider signature or IP allow-list | Delivery receipts |
| GET | `/messaging/sms-budget` | Admin | Credits used and cap for the month |

### 7.8 Dashboard, audit and files

| Method | Path | Access | Summary and notes |
| --- | --- | --- | --- |
| GET | `/dashboard/admin` | `dashboard.read` | Today's attendance, absentees, missing submissions, unpublished marks, delivery and dead-letter counts |
| GET | `/dashboard/teacher` | teacher | Today's sections and pending actions |
| GET | `/dashboard/platform` | SuperAdmin | Aggregates per school (counts only) |
| GET | `/audit-logs` | `audit.read` | Filters: entity, actor, date range; keyset paged; export |
| POST | `/files/upload-url` | authenticated | Pre-signed upload for allowed types and sizes; returns blob key |
| POST | `/files/{key}/confirm` | authenticated | Registers the file after upload; triggers scan |
| GET | `/files/{key}/download-url` | scoped | Short-lived signed download URL (5 minutes) |
| GET | `/health/live`, `/health/ready` | anonymous | Liveness and readiness probes (database, storage) |

### 7.9 Standard error codes (initial set)

`AUTH_INVALID_CREDENTIALS`, `AUTH_OTP_RATE_LIMITED`, `AUTH_TOKEN_REUSED`, `TENANT_NOT_RESOLVED`, `VALIDATION_FAILED`, `NOT_FOUND`, `CONFLICT_VERSION`, `ATTENDANCE_CUTOFF_PASSED`, `ATTENDANCE_SESSION_LOCKED`, `MARKS_SHEET_NOT_DRAFT`, `MARKS_CONFLICT`, `MARKS_INVALID_TRANSITION`, `IMPORT_VALIDATION_FAILED`, `SMS_BUDGET_EXCEEDED`, `FILE_TYPE_NOT_ALLOWED`, `RATE_LIMITED`, `CLIENT_UPGRADE_REQUIRED`. New codes are added to this list through OpenAPI changes.

## 8. Flutter app design

One Flutter codebase produces an Android build (teachers, parents, students) and a Windows build (admins and staff). The role claim in the token selects the navigation set, so there is one binary per platform.

### 8.1 Repository layout (monorepo)

```text
apps/school_app/            Flutter app (entry points, flavors dev/stg/prod)
  lib/features/<feature>/{data,domain,presentation}
packages/api_client/        generated from openapi/v1.json (never hand-edited)
packages/core/              result types, error mapping, logging, clock, utils
packages/design_system/     Material 3 theme, tokens, shared widgets
packages/sync_engine/       outbox, push/pull, conflict handling, Drift tables
packages/l10n/              ARB files (app_en.arb, app_hi.arb), generated localizations
```

### 8.2 Architecture decisions

| Concern | Choice | Rule for agents |
| --- | --- | --- |
| Layering | presentation, domain, data; dependencies point inward only | Widgets never call the API client or Drift directly; they use controllers that call use cases |
| State and DI | Riverpod with code generation; AsyncNotifier per screen | Providers are the DI container; no service locator |
| Routing | go_router with typed routes and role-based redirect guards | Notification taps deep-link to a typed route |
| Local DB | Drift on SQLite, encrypted with SQLCipher; key in flutter_secure_storage (Windows: DPAPI/Credential Locker) | Versioned migrations, one DAO per aggregate |
| HTTP | dio with interceptors: auth refresh, traceparent, idempotency key, client version, gzip | Refresh is serialized so parallel 401s trigger one refresh |
| Errors | RFC 7807 problem+json mapped to a sealed AppFailure keyed on the `code` field | UI text comes from localized strings per `code`, never from server `title` |
| Strings | ARB files, English and Hindi; lint rule bans hard-coded text | Fonts: Noto Sans and Noto Sans Devanagari, subset and bundled |
| Theme | Material 3, light and dark, text scale honoured up to 1.3 | Colours and spacing only via design_system tokens |

### 8.3 Role-based navigation and MVP screens

| Role (platform) | Screens |
| --- | --- |
| Teacher (Android) | Home with today's classes; roster; take attendance (daily or per period, default all present, 2 taps per exception); attendance history and edit request; marks entry grid per exam and subject; submit for approval; send reminder (audience picker, schedule); inbox; profile and language |
| Parent (Android) | Child switcher; child dashboard (today's status, attendance percentage); attendance calendar; published report cards and PDF viewer; announcements and reminders inbox with acknowledge; leave note (post-MVP stub hidden); consent and notice; device sessions |
| Student (Android) | Own attendance, published results, announcements; read-only; no messaging |
| Admin (Windows, also Android) | Dashboard (attendance today, missing submissions, unpublished marks, delivery stats); students and guardians list and detail; CSV import wizard with validation report; classes, sections, subjects, teaching assignments; exam setup; marks approval and publish; circulars composer; attendance reports and export; audit log viewer; school settings (cut-off, SMS cap) |
| Platform operator | Not in the app; a separate minimal web console is out of MVP, platform tasks use admin API calls and scripts |

### 8.4 Offline sync engine

- **Outbox:** Drift table `outbox(id uuid, op_type, entity_id, payload_json, idempotency_key, created_at, attempts, status)`. Every write updates local tables optimistically and enqueues one operation. Rows are deleted only after the server acknowledges them.
- **Operation id:** a client-generated UUIDv7 `op_id`, sent as the idempotency key. The server replays the stored result for duplicates.
- **Push:** `POST /sync/push` with up to 100 ops or about 200 KB, gzip-compressed. The response lists a result per op: applied, duplicate, rejected (with code) or conflict (with server state). A batch is never all-or-nothing.
- **Triggers:** connectivity change, app foreground, after each local write (debounced), and a 15-minute periodic task (WorkManager on Android).
- **Pull:** `GET /sync/pull?scope=&cursor=&limit=500`. The cursor is opaque and based on a server-assigned sequence. A `full_resync` signal wipes and reloads a scope when the cursor is too old or the schema version changed.
- **Clock skew:** the client learns a server-time offset from every response header and stamps `client_marked_at` with the corrected time.
- **Conflicts:** attendance rejections after the cut-off (`CUTOFF_PASSED`) move the op to an edit-request flow. Marks conflicts open a side-by-side resolve screen using the server version.
- **UI signals:** a global sync status chip (synced, syncing, offline), an unsynced badge on any record with pending ops, and a retry screen listing rejected ops with their reason.
- **Cached locally:** teacher rosters, assignments, timetable and 30 days of attendance; parent child profile, 60 days of attendance and report card metadata (PDFs on demand). Photos are not preloaded.

### 8.5 Platform and performance budgets

| Area | Requirement |
| --- | --- |
| Cold start | Under 3 seconds on a 2 GB RAM Redmi-class phone |
| Install size | 25 MB or less per ABI (app bundle with ABI splits) |
| Lists | Paginated, lazy; thumbnails only; no heavy animations |
| Windows | MSIX package, signed (code-signing certificate or Azure Trusted Signing); adaptive layout with NavigationRail, data tables and keyboard shortcuts; no FCM, so the app polls or uses an SSE stream for in-app refresh; verify SQLite DLL bundling in the first sprint |
| Privacy | No third-party analytics SDKs on parent and student builds; FLAG_SECURE on report card screens |

### 8.6 Frontend testing

- Unit tests for use cases and the sync engine (fake clock, fake server, fuzz with random disconnects).
- Widget and golden tests in English and Hindi at 1.0 and 1.3 text scale.
- integration_test for the core flows against a contract mock (Prism) of the OpenAPI spec.
- Release gate: flutter analyze with zero warnings and a minimum 70% coverage on domain and sync code.

## 9. Infrastructure and deployment

The MVP runs as a containerized stack deployed in two roles (API and worker). The **primary deployment target is a self-hosted Proxmox Virtual Environment (PVE) server** hosting a dedicated Linux VM or LXC running Docker Compose (PostgreSQL 16, MinIO, Caddy reverse proxy, and the application containers). This guarantees zero recurring cloud bills, full data sovereignty, and hardware-accelerated local performance. Migrating to the cloud in the future is seamless because the entire application is containerized with zero proprietary cloud dependencies.

### 9.1 Environments

| Environment | Where | Data | Notes |
| --- | --- | --- | --- |
| Local dev | Docker Compose: PostgreSQL 16, Azurite / MinIO, fake SMS and FCM stubs | Seed generator: 2 tenants, 1,000 students each | One command to start (`./dev.ps1 up`); used by developers and agents |
| Proxmox Server (Primary Production) | Proxmox VE VM or LXC (Debian 12 / Ubuntu 24.04) running `docker-compose.server.yml` | Real school data | Dedicated VM/LXC, Proxmox ZFS/LVM storage, automated `vzdump` snapshots + daily `pg_dump` |
| Cloud (Future Upgrade Option) | Managed containers & PostgreSQL in India region (e.g. AWS Mumbai, Azure Central India, or GCP) | Real school data | Seamless migration via container images and database restore |

### 9.2 Proxmox VE deployment architecture (Primary)

The application runs inside a dedicated Proxmox VE virtual machine or unprivileged LXC container:

```mermaid
flowchart TB
  subgraph pve["Proxmox VE Host"]
    subgraph guest["Dedicated Guest (Debian 12 / Ubuntu 24.04 LTS)<br/>4 vCPUs · 6–8 GB RAM · 60 GB VirtIO Disk"]
      caddy["Caddy Reverse Proxy<br/>Port 80/443 · Automated TLS"]
      api["Host.Api Container<br/>REST /api/v1 · JWT · Minimal APIs"]
      worker["Host.Worker Container<br/>Hangfire queues · Outbox poller · QuestPDF"]
      pg[("PostgreSQL 16 Container<br/>Persistent ZFS Volume · RLS enforced")]
      minio[("MinIO Container<br/>S3-compatible local bucket for PDFs & photos")]
      caddy --> api
      api --> pg
      api --> minio
      worker --> pg
      worker --> minio
    end
    pbs["Proxmox Backup / vzdump<br/>Nightly VM image snapshot"]
    guest -.-> pbs
  end
  client["Local Staff (LAN) & Parents (Internet / Cloudflare Tunnel)"] --> caddy
```

**Proxmox Sizing & Sizing Baseline:**
- **Guest OS**: Debian 12 (Bookworm) or Ubuntu 24.04 LTS Server.
- **vCPU**: 4 cores (QEMU `host` CPU type for maximum AES and encryption performance).
- **RAM**: 6 GB to 8 GB (PostgreSQL shared buffers 1–2 GB, API + Worker 1 GB, MinIO 512 MB, Linux OS disk cache 2–4 GB).
- **Disk**: 60 GB – 100 GB VirtIO SCSI with `Discard` (TRIM) enabled, hosted on a ZFS or LVM-thin pool.
- **Network**: VirtIO bridged adapter (`vmbr0`) assigned a static IP (e.g. `192.168.1.150`).
- **Disaster Recovery**:
  1. *Host-Level*: Proxmox nightly `vzdump` / Proxmox Backup Server (PBS) snapshot allows restoring the entire VM in under 3 minutes.
  2. *Data-Level*: Internal automated `pg_dump` script runs daily to create timestamped database archives.
- **External Parent Access (Optional)**: Can be securely exposed via **Cloudflare Tunnel** (zero router port forwarding required, free DDoS protection, and automatic SSL) or by forwarding ports 80/443 to Caddy.

### 9.3 Cloud migration roadmap (Future upgrade path)

Azure's official terms say a new account gets a $200 credit for 30 days, plus services that are free for 12 months and services that are always free. Specific free-tier limits come from third-party summaries and change often, so verify each line on the Azure pricing page before relying on it, especially availability in an India region.

| Need | Free-start option (verify) | Production upgrade |
| --- | --- | --- |
| Container registry | GitHub Container Registry (free) | Azure Container Registry Basic or Standard |
| API and worker | App Service F1 (reported 60 CPU-minutes a day, no always-on) is enough for demos only; Container Apps consumption free grant, or the $200 credit, for a real test | App Service P1v3 or Container Apps dedicated, minimum 2 replicas, API and worker split |
| PostgreSQL | Azure Database for PostgreSQL Flexible Server burstable tier if the 12-month free offer exists in Central India; otherwise Supabase or Neon in a Mumbai region with nightly dumps | General Purpose tier, zone-redundant HA, 35-day point-in-time restore, read replica |
| Object storage | Storage account, LRS hot, free allowance for new accounts | GZRS, lifecycle rules, private endpoints |
| Secrets | Key Vault (low operation volume is cheap) | Key Vault with RBAC and managed identity |
| Monitoring | Application Insights and Log Analytics with sampling and the monthly free ingestion allowance | Same, plus alert rules, workbooks and longer retention |
| Push | Firebase Cloud Messaging (free) | Same |
| SMS | Gateway sandbox, then prepaid credits | Primary and secondary gateway behind the abstraction |

**Recommended free-start plan.** Build and test locally with Docker Compose. For a hosted test, use the Azure free account: GitHub Container Registry for images, one Container Apps or App Service instance running API and worker together, Azure PostgreSQL if the free offer works in an India region (else Supabase Mumbai), one storage account, Key Vault and Application Insights. Expect a small paid baseline once the credit ends, mainly because Hangfire needs an always-on instance (see below). Put a calendar reminder at month 10 for the 12-month offers expiring.

**Hangfire caveat.** Scale-to-zero stops job processing, including notification fan-out and the SMS fallback timer. Keep at least one always-on replica for the worker role, and run Hangfire in the same process as the API until load requires a split (a config flag selects the role).

**Region.** Central India (Pune) primary; South India (Chennai) as the disaster-recovery target. All personal data, backups and logs stay in India.

### 9.3 CI/CD (GitHub Actions with OIDC to Azure, no stored secrets)

**Pull request pipeline**

1. Restore, build, `dotnet format` check, analyzers as errors.
2. Unit tests and architecture tests (module boundaries, no Domain reference to EF or ASP.NET).
3. Integration tests with Testcontainers PostgreSQL using real migrations and the `school_app` role, including the RLS leak suite.
4. Generate openapi/v1.json and run oasdiff; breaking changes fail the build.
5. Flutter: regenerate the API client, `flutter analyze`, unit, widget and golden tests.
6. CodeQL, dependency and secret scanning.

**Main pipeline**

1. Build and push the image tagged with the commit SHA.
2. Run the migration job as `school_owner` (expand/contract migrations, so old and new app versions both work).
3. Deploy to staging, run smoke tests and a short k6 load profile.
4. Manual approval, then deploy to production as a new revision with traffic shifting; automatic rollback on failed health checks.
5. Android: build a signed app bundle to the Play internal track; Windows: build and sign the MSIX, publish to a download location.

### 9.4 Infrastructure as code, backup and recovery

- **Bicep** modules for registry, app hosting, PostgreSQL, storage, Key Vault, monitoring and alerts, parameterized per environment. Terraform is acceptable if preferred, but pick one.
- **Secrets** live in Key Vault and are referenced by the app through managed identity. Nothing sensitive in the repository, images or pipeline logs.
- **Backups:** managed point-in-time restore (35 days in production), plus a weekly logical `pg_dump` to a separate storage account. If a free external Postgres is used, run a nightly dump from a scheduled Action. Blob soft delete (14 days) and versioning on.
- **Restore drill:** each quarter, restore the latest backup into staging and run the smoke suite.
- **Disaster recovery targets:** RPO 15 minutes, RTO 4 hours. Documented runbook covers regional failover (restore to South India, repoint DNS, redeploy from the image registry).

## 10. Security, observability, performance and testing

### 10.1 Security design (children's data, DPDP Act)

This section is engineering guidance, not legal advice; counsel should review consent and retention before launch.

| Area | Design |
| --- | --- |
| Transport and storage | TLS 1.2+ with HSTS; platform encryption at rest; database backups encrypted |
| Field-level protection | `IFieldProtector` (AES-GCM, data keys wrapped by a Key Vault key) for medical notes, disability data and any government ID fragment in `student_sensitive`; HMAC blind index only where lookup is required; never store a full Aadhaar number, at most the last 4 digits |
| Authentication | OTP for parents and students (hashed codes, 5-minute expiry, 5 attempts, per-mobile and per-IP limits, global SMS circuit breaker, generic responses to prevent enumeration); Argon2id for staff passwords with lockout; 15-minute access tokens, rotating refresh tokens with reuse detection |
| Authorization | Permission strings per role plus resource checks (teacher to assigned sections, parent to linked children); cross-tenant and cross-student access returns 404, never 403 |
| Tenant isolation | FORCE row-level security, fail-closed policy, interceptor that refuses to run without a tenant or an audited system scope, EF global filters as second layer |
| Consent | Versioned notice in English and Hindi shown at first parent login; per-purpose rows in `consent_record`; withdrawal supported in-app; no profiling, tracking or targeted ads on children, no third-party analytics SDKs in parent and student builds |
| Audit | Append-only `audit_log` for all writes, logins, exports, role changes and reads of sensitive fields; the app role has INSERT and SELECT only |
| Minimal notification content | No marks, medical or personal details in push or SMS text; messages carry a generic prompt to open the app |
| Uploads | Allow-listed types and size limits, antivirus scan job, private blobs, SAS URLs valid for 5 minutes |
| CSV import | Sanitize cells starting with `=`, `+`, `-`, `@`; detect UTF-8 or Windows-1252; row cap; dry run before commit |
| Mobile | SQLCipher database, secure token storage, FLAG_SECURE on report cards, root detection as a soft warning |
| Pipeline | SAST, dependency and secret scanning on every PR; third-party VAPT before onboarding paying schools |

### 10.2 Observability

- **Telemetry:** OpenTelemetry traces, metrics and logs exported to Application Insights; Serilog structured logs with `tenant_id` and trace id; mobile numbers and names masked, no PII in logs.
- **Custom metrics:** `attendance_submit_latency`, `alert_delivery_seconds`, `outbox_lag_seconds`, `sms_budget_used_ratio`, `dead_deliveries_total`, `sync_push_failure_ratio`, `otp_send_total`, `rls_system_scope_opened_total`.
- **Dashboards:** API health and latency; notification pipeline (queue depth, lag, delivery success by channel); per-tenant usage; database load.
- **Alerts:** absence-alert p95 delivery above 4 minutes; outbox lag above 60 seconds; dead deliveries rising; SMS budget above 80% for any school; 5xx rate above 1%; database connections near the pool limit; backup failure.

| SLO | Target |
| --- | --- |
| API availability | 99.5% monthly at MVP, 99.9% later |
| Read latency p95 | under 400 ms |
| Write latency p95 | under 800 ms |
| Absence alert delivery | 95% within 5 minutes of submission |
| Sync success | above 99% of operations applied or acknowledged |
| RPO and RTO | 15 minutes and 4 hours |

### 10.3 Performance and scaling plan

- **Indexes:** every tenant-owned index leads with `tenant_id`; attendance entries indexed on `(tenant_id, student_id, date)` and `(tenant_id, session_id)`; deliveries on `(tenant_id, status, next_attempt_at)`.
- **Partitioning:** attendance entries, deliveries and audit log partitioned by month, created two months ahead by a scheduled job (partition key included in the primary key).
- **Caching:** guardian-to-student links cached 60 seconds per user; rosters and timetables cached per school with event-driven invalidation (in-memory at MVP, Redis when more than one API instance needs shared invalidation).
- **Connection management:** pool size 20 to 30 per instance; per-transaction tenant setting only, so poolers in transaction mode are safe.
- **Load profiles (k6, staging):**

| Profile | Load | Pass criteria |
| --- | --- | --- |
| Morning peak | 500 teachers submit attendance for 60 students each, and 20,000 parents open the app, within 8:00 to 9:30 | p95 under targets, no 5xx above 0.5% |
| Absence fan-out | 5,000 absences in 10 minutes across 10 schools | 95% of pushes sent within 60 seconds, SMS fallback within 5 minutes |
| Results publish | One school publishes 1,500 report cards at once | PDFs generated within 15 minutes, no impact on attendance latency |
| Soak | 2 hours at 60% of peak | No memory growth, no connection leaks |

- **Scale-up path:** add API replicas, split the worker role, move to a managed queue, add a read replica for reports, move large tenants to their own database.

### 10.4 Test design

| Layer | Scope | Tooling |
| --- | --- | --- |
| Unit | Domain rules, handlers, validators, sync engine | xUnit, FluentAssertions; Flutter test |
| Architecture | Module boundaries, no controller to DbContext, system scope whitelist | NetArchTest |
| Integration | API plus real PostgreSQL with real migrations | Testcontainers |
| Tenant isolation | Every table with `tenant_id` has forced RLS and a policy; tenant A cannot read or write tenant B; unset tenant returns zero rows; API returns 404 across tenants | Generated test over `information_schema` |
| Contract | Server matches OpenAPI; client matches mock | oasdiff, Prism, Schemathesis |
| End to end | Core journeys: onboard school, import, mark attendance offline, parent receives alert, publish marks, report card | Flutter integration_test against staging |
| Load | Profiles in 10.3 | k6 |
| Security | OWASP ASVS checks, OTP abuse, JWT reuse, IDOR, CSV injection | Manual plus ZAP in CI |
| Device matrix | Android 8 to current, 2 GB and 4 GB devices, Hindi and English, Windows 10 and 11 | Real devices, Firebase Test Lab optional |

## 11. Work packages for development agents

The MVP splits into 13 work packages (WP), each owned by one agent role and one module or layer. Packages publish their contract (OpenAPI fragment, migration, interface) before implementation, so dependent packages and the Flutter app can start against mocks. Requirement IDs refer to the MVP SRD.

### 11.1 Hand-off protocol and shared rules

1. **Contracts first.** The first PR of every package contains only its contract: OpenAPI fragment, migration with RLS applied, `Contracts` project interfaces and integration events. Dependents may start when it merges.
2. **One owner per module and schema.** An agent edits only its module, its schema and its tests. Changes to another module's contract go through a PR to that module's `Contracts` project, reviewed by its owner.
3. **Only `Contracts` is shared.** No module references another module's Domain, Application or Infrastructure project; architecture tests enforce this.
4. **Mock until real.** Flutter work uses the Prism mock of `openapi/v1.json` until the backend package is merged, then switches to staging.
5. **PR gates (all required):** build with analyzers as errors; unit tests; architecture tests; Testcontainers integration tests including the RLS leak suite; OpenAPI diff with no breaking change; format check; for Flutter, `flutter analyze` and golden tests.
6. **Definition of Done (every package):** code merged to main behind the gates; migrations reversible or expand/contract; OpenAPI and docs updated; unit and integration tests for every acceptance criterion; no PII in logs; permission checks and audit events present for each write; metrics added from Section 10.2; seed data and a short README in the module folder; deployed to staging and smoke-tested.

### 11.2 Dependency overview

Arrows show what must merge before the next package can build on it. Messaging (WP8) needs only the kernel and identity, so it runs in parallel with tenancy and records.

> Diagram: work package dependencies · 13 packages, critical path WP1 to WP6

```mermaid
flowchart LR
  %% Foundation and tenancy gate everything; attendance closes the critical path
  subgraph alongside["Alongside: WP12 starts after WP1; WP13 needs nothing"]
    WP12["WP12<br/>QA"]
    WP13["WP13<br/>Security"]
  end
  WP1["WP1<br/>Platform"] ==> WP2["WP2<br/>Kernel"] ==> WP3["WP3<br/>Identity"] ==> WP4["WP4<br/>Tenancy"] ==> WP5["WP5<br/>Records"] ==> WP6["WP6<br/>Attendance"]
  WP3 --> WP8["WP8<br/>Messaging"]
  WP5 --> WP7["WP7<br/>Academics"]
  WP6 --> WP9["WP9<br/>Dashboard"]
  WP9 --> WP11["WP11<br/>Features"]
  WP10["WP10<br/>App shell"] -- "builds against API mocks, then staging" --> WP11
  classDef crit fill:#e8f0fe,stroke:#1a73e8,stroke-width:2px
  class WP1,WP2,WP3,WP4,WP5,WP6 crit
```

Key: critical path WP1 to WP6 (highlighted, thick arrows).

WP10 starts early against API mocks and WP11 follows once the module contracts exist. WP9 also needs tenancy (WP4) and attendance (WP6).

### 11.3 Package specifications

**WP1 Platform and DevOps**

| Field | Detail |
| --- | --- |
| Owner role | DevOps agent |
| Scope | Monorepo skeleton, solution layout, Docker Compose dev stack, GitHub Actions templates, Bicep modules, environments, secrets conventions, branch and release rules |
| Depends on | None |
| Publishes first | Repo skeleton, CI templates, local dev stack, environment variable contract |
| Deliverables | `docker-compose.yml`, `.github/workflows/*`, `infra/*.bicep`, `docs/runbooks/*` (deploy, rollback, restore) |
| Acceptance | A new clone runs the full stack with one command; PR pipeline runs all gates; staging deploy works from main; rollback tested |
| SRD IDs | NFR deployment, availability, backup |

**WP2 Shared kernel and host**

| Field | Detail |
| --- | --- |
| Owner role | Backend platform agent |
| Scope | `SharedKernel` (Result, errors, problem details), command and query handler pipeline (validation, transaction, audit, idempotency), tenant context and connection interceptor, system scope, transactional outbox and poller, Hangfire setup, OpenTelemetry, rate limiting, architecture tests, RLS migration helper |
| Depends on | WP1 |
| Publishes first | `SharedKernel` project, `ApplyTenantRls(table)` helper, role migration `0000_roles_and_rls_helpers.sql`, problem-details contract |
| Deliverables | `src/SharedKernel`, `src/Host.Api`, `src/Host.Worker`, `tests/Architecture.Tests`, `tests/Rls.Tests` |
| Acceptance | Requests without a tenant fail closed; leak suite passes on a sample table; outbox delivers an event exactly once to a test subscriber; idempotent POST replays stored result |
| SRD IDs | Tenant isolation, audit, idempotency NFRs; ADM-3 (audit trail foundation) |

**WP3 Identity and RBAC**

| Field | Detail |
| --- | --- |
| Owner role | Backend identity agent |
| Scope | Users, memberships, OTP request and verify, staff email and password login, password reset, JWT issue, refresh rotation with reuse detection, device sessions, school switching, permission catalog, policy handlers |
| Depends on | WP2 |
| Publishes first | Auth OpenAPI fragment, claims specification, permission catalog, `Identity.Contracts` (`ICurrentUser`, `IPermissionChecker`) |
| Deliverables | `Identity.*` projects, schema `identity`, migrations, endpoints under `/auth`, `/me`, `/devices` |
| Acceptance | OTP limits enforced; refresh reuse revokes the family; role change forces re-auth via `ver`; parent with two schools can switch; unknown numbers get generic responses |
| SRD IDs | AUTH-1 to AUTH-4 |

**WP4 Tenancy, onboarding and CSV import**

| Field | Detail |
| --- | --- |
| Owner role | Backend tenancy agent |
| Scope | School creation by platform operator, academic years, terms, classes, sections, subjects, school settings (cut-off, SMS cap, grading scale), import jobs for students, guardians and staff with validation report and dry run |
| Depends on | WP2, WP3 |
| Publishes first | Migrations for `school`, `academic_year`, `class`, `section`, `subject`, `school_settings`; import file format spec and CSV templates |
| Deliverables | `Tenancy.*` projects, endpoints `/platform/schools`, `/schools/current/*`, `/imports` |
| Acceptance | 1,000-row import completes with per-row errors; dry run commits nothing; re-import is idempotent; settings changes are audited |
| SRD IDs | TEN-1 to TEN-3, PLT-1, STU-5 (import) |

**WP5 Records**

| Field | Detail |
| --- | --- |
| Owner role | Backend records agent |
| Scope | Students, enrollments, guardians, guardian links and consent link, staff, teaching assignments, sensitive fields with field encryption, consent records, search and filters, soft delete, year-end promotion (basic) |
| Depends on | WP4 |
| Publishes first | Student and guardian OpenAPI, `Records.Contracts` (`IStudentDirectory`, `IGuardianLinks`) |
| Deliverables | `Records.*` projects, schema `records`, endpoints `/students`, `/guardians`, `/staff`, `/teaching-assignments`, `/consents` |
| Acceptance | Parent sees only linked children; teacher sees only assigned sections; sensitive fields encrypted and read-audited; consent version recorded |
| SRD IDs | STU-1 to STU-5, consent requirements |

**WP6 Attendance and sync**

| Field | Detail |
| --- | --- |
| Owner role | Backend attendance agent |
| Scope | Attendance sessions and entries (daily and period), cut-off rules, edit requests, audit of changes, reports and export, `/sync/push` and `/sync/pull` for attendance, absence event to messaging |
| Depends on | WP5, WP2 |
| Publishes first | Attendance and sync OpenAPI, sync protocol document, `Attendance.Contracts` events (`AttendanceSubmitted`, `AbsenceRecorded`) |
| Deliverables | `Attendance.*` projects, schema `attendance` with partitioned tables, endpoints `/attendance/*`, `/sync/*` |
| Acceptance | Duplicate op ids replay results; post-cut-off teacher edits rejected with `CUTOFF_PASSED`; admin edits need a reason; 60-student submit under 800 ms p95; absence event emitted in the same transaction |
| SRD IDs | ATT-1 to ATT-7 |

**WP7 Academics and report cards**

| Field | Detail |
| --- | --- |
| Owner role | Backend academics agent |
| Scope | Exams, exam subjects, grade scales, mark sheets with draft, submitted, approved, published states, versioned mark entries, bulk entry and Excel upload, report card PDF generation (QuestPDF, English and Hindi fonts), publish event |
| Depends on | WP5 |
| Publishes first | Marks OpenAPI, mark sheet state machine spec, report card template |
| Deliverables | `Academics.*` projects, schema `academics`, endpoints `/exams`, `/mark-sheets`, `/report-cards` |
| Acceptance | Published marks locked; corrections create a new version with approval; conjunct characters render correctly in Hindi PDFs; 1,500 PDFs generated in 15 minutes |
| SRD IDs | ACA-1 to ACA-5 |

**WP8 Messaging and notifications**

| Field | Detail |
| --- | --- |
| Owner role | Backend messaging agent |
| Scope | Notifications, audience resolver, delivery rows, fan-out jobs, FCM adapter, SMS gateway abstraction and first adapter, DLR webhooks, push to SMS fallback, retries and dead letters, SMS ledger and caps, templates, scheduled and recurring reminders, inbox, read and acknowledge |
| Depends on | WP2, WP3 |
| Publishes first | `INotificationPublisher` contract, template catalogue, `ISmsGateway` interface, DLR webhook spec, messaging OpenAPI |
| Deliverables | `Messaging.*` projects, schema `messaging`, endpoints `/notifications`, `/inbox`, `/webhooks/sms/*`, `/deliveries/*` |
| Acceptance | 95% of absence alerts delivered within 5 minutes in the load profile; no duplicate sends under retries; budget cap blocks bulk but not OTP; dead deliveries visible to admin |
| SRD IDs | COM-1 to COM-7 |

**WP9 Admin dashboard and audit**

| Field | Detail |
| --- | --- |
| Owner role | Backend admin agent |
| Scope | Audit log writer and query API, dashboard aggregates (today's attendance, missing submissions, unpublished marks, delivery stats), platform operator endpoints, export jobs |
| Depends on | WP4, WP6 |
| Publishes first | `IAuditWriter` contract, dashboard OpenAPI |
| Deliverables | `Dashboard.*` and `Audit.*` projects, endpoints `/dashboard`, `/audit-logs`, `/platform/*` |
| Acceptance | Audit is append-only for the app role; dashboard queries under 300 ms p95 on 1,000 students; system scope use is logged |
| SRD IDs | ADM-1 to ADM-3, PLT-1 |

**WP10 Flutter shell**

| Field | Detail |
| --- | --- |
| Owner role | Flutter platform agent |
| Scope | Monorepo packages, design system, theming, i18n (English and Hindi), router and role guards, auth flow, Drift with SQLCipher, dio client with interceptors, API client generation, sync engine, error mapping, flavors |
| Depends on | WP3 spec (mock first) |
| Publishes first | `packages/*`, app skeleton, design system, sync engine public API |
| Deliverables | `apps/school_app`, `packages/{api_client,core,design_system,sync_engine,l10n}`, goldens, sync fuzz tests |
| Acceptance | Login via OTP against mock and staging; offline write, reconnect and sync with no loss or duplicates under fuzzed disconnects; Android and Windows builds run |
| SRD IDs | Client NFRs (offline, localization, accessibility, performance) |

**WP11 Flutter features**

| Field | Detail |
| --- | --- |
| Owner role | Flutter feature agents (teacher, parent and student, admin) |
| Scope | Screens listed in Section 8.3, built per feature folder against the OpenAPI mock, then staging |
| Depends on | WP10 and the OpenAPI fragments of WP4 to WP9 |
| Publishes first | Screen list and route map per role |
| Deliverables | `lib/features/*`, widget and golden tests, integration tests per journey |
| Acceptance | Teacher takes attendance in two taps per exception, offline; parent sees alert and report card; admin completes import wizard; cold start under 3 seconds on target device |
| SRD IDs | Client side of ATT, STU, ACA, COM, ADM, AUTH |

**WP12 QA and test automation**

| Field | Detail |
| --- | --- |
| Owner role | QA agent |
| Scope | Test strategy, seed data generator, RLS leak suite maintenance, contract tests, end-to-end journeys, k6 load profiles, device matrix, regression pack |
| Depends on | WP1 |
| Publishes first | Test strategy, seed generator (2 tenants, 1,000 students each), load profiles |
| Deliverables | `tests/*`, `load/*.js`, test reports in CI |
| Acceptance | All Section 10.3 profiles pass on staging; zero cross-tenant leaks; every SRD requirement has a linked test (traceability) |
| SRD IDs | Traceability matrix |

**WP13 Security and compliance**

| Field | Detail |
| --- | --- |
| Owner role | Security agent |
| Scope | Threat model, DPDP artifacts (consent notices in English and Hindi, data processing agreement template, retention matrix, breach runbook), DLT template submission pack, pen-test preparation |
| Depends on | None |
| Publishes first | Consent text, retention matrix, DLT template list |
| Deliverables | `docs/security/*`, consent text resources used by WP5 and WP11 |
| Acceptance | Threat model reviewed; DLT templates submitted in sprint 1; legal review checklist complete before pilot |
| SRD IDs | Compliance requirements |

## 12. Delivery sequence, risks and open items

### 12.1 Sprint plan (2-week sprints, about 12 sprints to a pilot-ready MVP)

The plan assumes several agents working in parallel with human review at each merge. Durations are planning estimates and should be re-baselined after sprint 2.

| Sprint | Backend | Flutter | Platform, QA and compliance | Exit criteria |
| --- | --- | --- | --- | --- |
| 1 | WP2 kernel start: tenant context, RLS helper, handler pipeline | WP10 skeleton, design system, Windows spike (SQLite, MSIX) | WP1 repo, CI, dev stack; WP13 DLT template submission and threat model | Repo builds; local stack runs; DLT templates submitted |
| 2 | WP2 finish: outbox, Hangfire, idempotency, architecture tests; WP3 start | WP10 router, i18n, Drift, API client generation from mock | WP12 seed generator and RLS leak suite | Leak suite green on sample table; OpenAPI mock published |
| 3 | WP3 identity: OTP, JWT, refresh, device sessions | WP10 auth flow, sync engine design | Staging environment and pipeline | OTP login works end to end on staging |
| 4 | WP4 tenancy, settings, import (start); WP8 start: pipeline, FCM adapter | WP10 sync engine; WP11 admin shell | Bicep for staging and prod skeleton | School created and settings editable |
| 5 | WP4 import finish; WP5 students and guardians | WP11 admin: import wizard, students | Contract tests in CI | 1,000-row import passes |
| 6 | WP5 finish (consent, sensitive fields); WP6 attendance sessions and entries | WP11 teacher: roster, attendance (online) | Load test baseline | Attendance saved with audit |
| 7 | WP6 sync endpoints, cut-off, reports; WP8 SMS adapter, fallback, ledger | WP11 teacher offline attendance; sync fuzz tests | Offline and sync E2E journeys | Offline attendance syncs without loss |
| 8 | WP7 exams, mark sheets, workflow; WP8 announcements, receipts | WP11 teacher marks entry; parent attendance and inbox | Device matrix on low-end phones | Absence alert reaches a parent device |
| 9 | WP7 report cards PDF, publish event; WP9 audit and dashboard | WP11 parent report cards; admin dashboard | Hindi PDF and font verification | Report card published and delivered |
| 10 | Hardening: performance, partitions, caching, rate limits | Polish, accessibility, localization review | Full load profiles; pen-test preparation | Section 10.3 profiles pass |
| 11 | Bug fixing, backup and restore drill, runbooks | Release candidates: Play internal track, Windows MSIX | VAPT, legal review of consent and retention | No critical or high open defects |
| 12 | Pilot onboarding support, monitoring tuning | Pilot feedback fixes | Pilot go-live checklist | One school live on production |

### 12.2 Top technical risks

| Risk | Mitigation |
| --- | --- |
| Cross-tenant data leak through RLS misconfiguration or pooler state | FORCE RLS, fail-closed policy, interceptor guard, generated leak test over every table, pen test, system scope whitelist |
| Absence alerts miss the 5-minute target (FCM delay, SMS lag, template rejection) | Critical queue, SMS fallback at 3 minutes, lag alerting, second gateway behind the abstraction, DLT templates submitted in sprint 1 |
| Sync data loss or duplicates | Idempotent op ids, per-op results, outbox rows never deleted before acknowledgement, fuzz and clock-skew tests, visible unsynced badge |
| Free-tier limits (database pause, no point-in-time restore, sleeping workers, 12-month expiry) | Nightly dumps, always-on worker, Bicep portability, month-10 reminder, small paid baseline budgeted |
| SMS cost and OTP abuse | Per-school budgets, OTP rate limits and global breaker, India numbers only, push first |
| Low-end device performance and Hindi rendering | Performance budget, real 2 GB devices, font subsetting, Devanagari golden tests and PDF checks |
| Regulatory drift (DPDP rules, DLT, data residency) | Versioned consent, retention config table, legal review before pilot, India-region logs and backups, no third-party analytics on child builds |
| Parallel agent integration drift | OpenAPI-first with diff gate, architecture tests, one owner per module, contracts as the only shared surface, nightly integration build |
| Flutter on Windows gaps (printing, SQLite packaging, push) | Windows spike in sprint 1; fall back to a web admin portal for heavy screens if blocked |
| QuestPDF licence or Hindi shaping issues | Verify the Community licence terms at adoption; keep the PDF renderer behind an interface so it can be swapped |

### 12.3 Open items and assumptions needing a decision

- [ ] Free Azure account: confirm India-region availability of the PostgreSQL free offer and Container Apps free grant on the Azure pricing page; otherwise use Supabase or Neon in Mumbai for the database.
- [ ] SMS gateway choice and the DLT principal entity (the school, or your company); registration lead time affects the pilot date.
- [ ] Does the pilot school need Hindi only, or other regional languages in the first release?
- [ ] Is the platform operator console a script-based process for the MVP, or should a small web console be added?
- [ ] Retention periods (audit logs, attendance, marks, delivery logs) need legal confirmation.
- [ ] Windows distribution: Microsoft Store (free for individuals) or a signed installer download, which needs a code-signing certificate.
- [ ] Assumption: academic year runs April to March, and attendance cut-off is a per-school setting.
- [ ] Assumption: one pilot school of about 1,000 students; peak load figures in Section 10.3 scale from that.
