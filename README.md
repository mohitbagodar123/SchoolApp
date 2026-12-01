# Vidyalaya (विद्यालय) — School Management Platform

[![CI Build & Test](https://img.shields.io/badge/build-passing-brightgreen.svg)]()
[![Tests](https://img.shields.io/badge/tests-118%20passed-brightgreen.svg)]()
[![Target](https://img.shields.io/badge/target-Proxmox%20VE%20%7C%20Docker-blue.svg)]()
[![.NET](https://img.shields.io/badge/.NET-10.0-purple.svg)]()
[![Flutter](https://img.shields.io/badge/Flutter-3.x-blue.svg)]()

Vidyalaya is an offline-first, multi-tenant School Management platform engineered specifically for Indian K-12 private and budget schools. It features a modular monolith backend (**ASP.NET Core .NET 10**) running fail-closed PostgreSQL Row-Level Security (RLS), and a cross-platform client (**Flutter for Android & Windows Desktop**).

---

## Work Packages Status

| Work Package | Focus Area | Status | Passing Tests |
| :--- | :--- | :---: | :---: |
| **WP1** | Repository Scaffolding, Dev Environment & CI | ✅ Complete | — |
| **WP2** | Multi-Tenant Kernel, RLS Interceptor, CQRS & Outbox | ✅ Complete | 6 tests |
| **WP3** | Identity, RBAC, JWT Auth & Permissions | ✅ Complete | 7 tests |
| **WP4** | Tenancy Setup, Academic Structure & CSV Import | ✅ Complete | 21 tests |
| **WP5** | Student Records, AES Field Encryption & DPDP Consent | ✅ Complete | 10 tests |
| **WP6** | Attendance Engine, Offline Sync & Cut-Off Rules | ✅ Complete | 15 tests |
| **WP7** | Academics, CBSE 9-Pt Grading & QuestPDF Report Cards | ✅ Complete | 23 tests |
| **WP8** | Messaging, DLT-Compliant SMS & Background Outbox Worker | ✅ Complete | 15 tests |
| **WP9** | Admin Dashboard, Audit Log & Platform Operator Console | ✅ Complete | 19 tests |
| **WP10** | Flutter Client Monorepo, Offline Drift & Sync Engine | ✅ Complete | Client scaffold |
| **WP11** | Flutter Feature Screens (Attendance, Marks, Parent Portal, Timetable, Fees, Admit/ID Cards) | ✅ Complete | Feature screens |
| **WP12** | Persona Workspaces, Smart Parent Tracking, Security Hardening & Proxmox/Cloudflare Demo | ✅ Complete | Verified build & analyze |

*Overall Backend Test Suite: **118 tests passing, 0 failures, 0 warnings across 10 test suites**.*

---

## Architectural Highlights

- **Modular Monolith**: Modules (`Identity`, `Tenancy`, `Records`, `Attendance`, `Academics`, `Messaging`, `Audit`, `Dashboard`) interact solely via `*.Contracts` and transactional outbox integration events. NetArchTest guarantees zero direct cross-module entity leaks.
- **Fail-Closed Multi-Tenancy**: PostgreSQL 16 `FORCE ROW LEVEL SECURITY` with `TenantTransactionInterceptor` configuring session variables per transaction.
- **Append-Only Audit Log**: Strict immutable audit logging (`ADM-004`, `PLT-006`) with database role restricted to `INSERT` and `SELECT` only.
- **Offline-First Classroom Ops**: Drift + SQLite on Android/Windows desktop with UUIDv7 IDs, client-side change journals, and two-way sync protocol (`/sync/push`, `/sync/pull`).
- **CBSE 9-Point Grading & QuestPDF**: High-fidelity A4 report cards generated using QuestPDF with bilingual English and Hindi (Devanagari) font embedding.
- **Indian DLT Compliance**: SMS pipeline enforcing mandatory Principal Entity ID, Header ID, and registered DLT Template IDs with tenant monthly SMS quotas.
- **Self-Hosted Deployment Target**: Engineered for local **Proxmox Virtual Environment (PVE)** running on Debian/Ubuntu VM/LXC with Docker Compose, MinIO, and Caddy reverse proxy.

---

## Quick Start (Development)

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/)
- [Docker & Docker Compose](https://www.docker.com/)
- [Flutter 3.x](https://flutter.dev/) (for client development)

### Local Services Setup
```powershell
# Start local PostgreSQL 16 and MinIO
docker compose up -d

# Build all projects in solution
dotnet build Vidyalaya.sln

# Run all 118 unit and integration tests
dotnet test Vidyalaya.sln --nologo
```

### Run API & Background Worker
```powershell
# Run API Host
dotnet run --project src/Host.Api/Host.Api.csproj

# Run Background Worker Host
dotnet run --project src/Host.Worker/Host.Worker.csproj
```
