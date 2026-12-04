# School Management App: Product Requirements Document

2026-10-28 · Mohit Kumar

## 1. Overview

This PRD defines a multi-tenant School Management platform for Indian K-12 schools, delivered as one cross-platform app for Windows (admin and staff desktops) and Android (teachers, parents, students). The MVP replaces paper registers and WhatsApp groups with digital attendance, student records, performance reports to parents, and teacher reminders.

**Problem.** Schools run on paper attendance, Excel marks sheets, and unstructured WhatsApp groups. Parents learn about absences and poor results late, teachers lose hours to clerical work, and admins have no single view of the school.

**Vision.** One reliable system of record per school, where every update (a mark, an absence, a homework note) reaches the right parent within minutes.

**Goals**

- Cut teacher attendance time to under 2 minutes per class.
- Notify parents of an absence within 5 minutes of attendance submission.
- Onboard a new school (data import to first attendance) in under 1 day, without engineering help.
- Support 500+ schools and 500,000+ users on one platform without re-architecture.

**Success metrics (first 6 months after launch per school)**

| Metric | Target |
| --- | --- |
| Daily attendance submitted by teachers | 90% of class-periods |
| Parents who log in at least once a week | 60% |
| Push/SMS delivery within 5 minutes | 95% |
| School onboarding time | under 1 day |
| Crash-free sessions (Android) | 99.5% |

**Assumptions.** Market is India (CBSE, ICSE and state boards, English plus Hindi at launch, other regional languages later). Many parents use low-end Android phones on patchy networks, so offline tolerance and low data use matter. Compliance baseline is the DPDP Act 2023, with verifiable parental consent for children's data. Cloud provider is not fixed; the design stays cloud-agnostic.

## 2. User personas

Four primary roles plus a platform-level operator. Access is role-based and scoped to one school (tenant).

| Persona | Primary device | Goals | Pain points today |
| --- | --- | --- | --- |
| Admin (principal, office staff) | Windows desktop, some Android | Run the school: enrol students, manage classes and staff, see attendance and result dashboards, send circulars, configure academic year | Scattered Excel files, manual report cards, no real-time visibility, slow parent outreach |
| Teacher (class teacher, subject teacher) | Android phone/tablet, Windows in staff room | Mark attendance fast, enter marks, view class roster and student history, send reminders and homework notes, apply for leave | Paper registers, repeated data entry, calling parents one by one |
| Parent / guardian | Android phone (often low-end, one phone for several children) | See child's attendance, marks, homework, circulars; get alerts for absence and results; message teacher; pay fees (Phase 2) | Finding out late, missing circulars in WhatsApp noise, no performance history |
| Student (mainly grade 6 and up) | Android phone/tablet, shared devices | See timetable, homework, attendance, own results, announcements | Forgetting deadlines, unclear schedule changes |
| Platform Super-Admin (our team) | Web/Windows back office | Onboard schools, manage plans and limits, monitor health, support | Needs tenant isolation and audit without touching school data casually |

**Role notes.** A parent account can link several children, possibly across schools. A teacher can hold several roles (class teacher of 7A, subject teacher for 8B and 9A). Students under 13 have restricted, read-only access and no direct messaging.

## 3. Scope and phasing

The MVP covers the daily loop of a school: who came, how they are doing, and telling parents. Everything else is phased.

| Module | MVP (Phase 1) | Phase 2 | Phase 3 |
| --- | --- | --- | --- |
| Tenancy and onboarding | School setup, bulk CSV import, roles | Self-serve signup, plans | Enterprise SSO, white-label |
| Attendance | Daily and period-wise, parent absence alerts | Biometric/QR check-in, bus attendance | Geo-fenced staff attendance |
| Student records | Profile, guardians, class, documents | Health records, transfer certificates | Alumni records |
| Performance | Marks entry, exam setup, report card PDF to parents | Grade analytics, trend alerts, CCE/board formats | AI risk flags for struggling students |
| Communication | Teacher reminders, announcements, push + SMS | Two-way teacher-parent chat, WhatsApp channel | Voice/IVR notices |
| Timetable and homework | View timetable, homework posts | Substitution management, submissions | Learning content, online classes |
| Fees | Out of scope | Fee structures, receipts, UPI payments | Scholarships, accounting export |
| Leave and events | Student leave request, staff leave | Event calendar, PTM booking | Transport, library, hostel |

**Out of scope for MVP:** online classes, exam proctoring, payroll, transport tracking, an LMS, and an iOS build (the single-codebase choice keeps iOS open later).

## 4. Functional requirements

Priority: P0 = MVP must-have, P1 = MVP should-have, P2 = Phase 2+.

### 4.1 Tenancy, onboarding and identity

| ID | Requirement | Pri |
| --- | --- | --- |
| TEN-1 | Each school is an isolated tenant; no query may return another school's data | P0 |
| TEN-2 | Super-admin creates a school, sets academic year, board, languages, plan limits, and provisions the initial Principal account (`Implemented`) | P0 |
| TEN-3 | Bulk import of students, guardians, staff and classes from CSV/Excel with validation report and dry-run (`Implemented`) | P0 |
| AUTH-1 | Login by mobile number + OTP (parents/students); email/password for staff; restrictive Email + Password + Master PIN MFA (+ optional IP allowlist) for `SuperAdmin` (`Implemented`) | P0 |
| AUTH-2 | Role-based access control: Admin, Teacher, Parent, Student, plus custom roles later | P0 |
| AUTH-3 | One parent login shows all linked children, even across schools | P0 |
| AUTH-4 | Device/session management, forced logout, audit log of admin actions | P1 |

### 4.2 Attendance management

| ID | Requirement | Pri |
| --- | --- | --- |
| ATT-1 | Teacher marks class attendance (present, absent, late, leave) in 2 taps per student, default all present | P0 |
| ATT-2 | Daily (class teacher) and period-wise (subject teacher) modes, per school setting | P0 |
| ATT-3 | Works offline; marks sync automatically, with conflict rule: latest edit by authorised teacher wins, all edits audited | P0 |
| ATT-4 | Absence triggers a parent push (SMS fallback) within 5 minutes; school can set a cut-off time | P0 |
| ATT-5 | Edits after cut-off need a reason and are visible to admin | P1 |
| ATT-6 | Reports: student, class, monthly, defaulters below threshold (e.g. under 75%); export to Excel/PDF | P0 |
| ATT-7 | Staff attendance and leave approval | P1 |
| ATT-8 | QR/biometric/RFID check-in integration | P2 |

### 4.3 Student records

| ID | Requirement | Pri |
| --- | --- | --- |
| STU-1 | Profile: admission no., name, DOB, class/section, guardians, address, photo, medical notes, previous school | P0 |
| STU-2 | Guardian linking with relationship and primary contact; multiple children per guardian | P0 |
| STU-3 | Document storage (birth certificate, ID, transfer certificate) with access control | P1 |
| STU-4 | Year-end promotion, section change, transfer-out with history preserved | P1 |
| STU-5 | Searchable, filterable student list; export; field-level permissions (e.g. medical visible to admin and class teacher only) | P0 |
| STU-6 | Behavioural and achievement notes by teachers, visible per privacy setting | P2 |

### 4.4 Academics and performance

| ID | Requirement | Pri |
| --- | --- | --- |
| ACA-1 | Configure subjects, classes, terms, exams, max marks, weightage, and grading scale (marks, grade, CGPA) | P0 |
| ACA-2 | Teacher enters marks per exam per subject; bulk entry via grid and Excel upload; lock after publish | P0 |
| ACA-3 | Marks workflow: draft, submitted, approved by class teacher or admin, published | P0 |
| ACA-4 | Auto-generated report card PDF with school branding, remarks and attendance summary | P0 |
| ACA-5 | On publish, parents are notified and receive the report card in-app and as a PDF link; read receipt tracked | P0 |
| ACA-6 | Student performance view: subject-wise trend across exams, class average comparison (anonymised) | P1 |
| ACA-7 | Alerts to teacher and parent when marks drop sharply or attendance falls below threshold | P2 |
| ACA-8 | Board-specific report formats (CBSE CCE, ICSE, state) as templates | P2 |

### 4.5 Communication, reminders and notifications

| ID | Requirement | Pri |
| --- | --- | --- |
| COM-1 | Teacher sends a reminder or note to a student, a section, a class, or selected parents (homework due, bring item, exam tomorrow) | P0 |
| COM-2 | Scheduled and recurring reminders (e.g. every Friday 4 pm) | P0 |
| COM-3 | Admin announcements and circulars to all, a class, or a role; attachments (PDF/image) | P0 |
| COM-4 | Channel order: in-app push first, SMS fallback if undelivered or no app install; per-school SMS budget caps | P0 |
| COM-5 | Templates and quick replies; messages in English and Hindi, with parent language preference | P1 |
| COM-6 | Delivery and read status per recipient; resend to unread | P1 |
| COM-7 | Parents can acknowledge or reply to a notice (yes/no, e.g. consent for trip); full chat later | P1 |
| COM-8 | Teacher-parent two-way chat with moderation, working hours and admin audit | P2 |
| COM-9 | WhatsApp Business channel | P2 |

### 4.6 Timetable, homework and leave (Adoption Drivers)

| ID | Requirement | Pri | SRD Ref | Status |
| --- | --- | --- | --- | --- |
| TTB-1 | Admin builds weekly timetable per class and teacher; conflict detection | P1 | `TTB-001` | Planned |
| TTB-2 | Students and parents view today's and weekly timetable; changes notify instantly | P1 | `TTB-003` | Planned |
| TTB-3 | 1-tap substitute teacher coverage when staff is on leave | P1 | `TTB-002` | Partial (`SubstituteGrant` API ready) |
| HW-1 | Teacher posts homework with due date and attachment; students and parents see it in daily diary | P1 | `HW-001` to `HW-004` | Implemented (`HW-001`, `HW-003`, `HW-004`; `HW-002` Partial) |
| LV-1 | Parent submits student leave request; class teacher approves; attendance auto-marks as leave | P1 | `LV-001` to `LV-003` | Implemented |

### 4.7 Administration, Commercial & Platform Multipliers

| ID | Requirement | Pri | SRD Ref | Status |
| --- | --- | --- | --- | --- |
| ADM-1 | Admin dashboard: today's attendance, absentees, unpublished marks, message delivery stats | P0 | `ADM-001` | Implemented |
| ADM-2 | Manage classes, sections, subjects, teacher assignments, academic years | P0 | `TEN-002` | Implemented |
| ADM-3 | Audit trail of who changed attendance, marks, and student data | P0 | `AUD-001` | Implemented |
| ADM-4 | Data export and school-level backup/restore request | P1 | `DAT-001` | Implemented |
| PRO-1 | Annual student promotion and rollover wizard (Class N to Class N+1) preserving history | P1 | `PRO-001` to `PRO-003` | Implemented |
| CER-1 | Serial-numbered Transfer Certificate (TC) and Bonafide Certificate QuestPDF generation | P1 | `PRO-004` | Implemented |
| CMP-1 | UDISE+ PEN & APAAR ID ("One Nation, One Student ID") student fields and compliance export | P1 | `STU-012` | Implemented |
| CAL-1 | School holiday calendar & events manager (`SchoolEvent` CRUD & calendar view) | P1 | `CAL-001` | Implemented |
| PLT-1 | Super-admin console: tenants, plan limits, usage, SMS credits, feature flags per school | P0 | `PLT-001` | Implemented |
| PLT-2 | In-app feedback, parent helpdesk tickets, and support ticket link | P2 | `SUP-001` | Planned |
| PTM-1 | Two-way moderated teacher-parent chat (no phone number exposure) & PTM slot booking | P2 | `COM-015`, `PTM-001` | Planned |
| CRM-1 | Admissions enquiry CRM, document checklist, and 1-click convert to enrolled student | P2 | `CRM-001` to `CRM-002` | Planned |
| FEE-1 | Fee structure editor, class-wise student fee roster, UPI & cash counter sessions, late fees, credit ledger, QuestPDF receipts, dues reminders | P2 | `FEE-001` to `FEE-008` | Implemented |
| AI-1 | AI Early Academic Risk Warning (flags score decline >= 15% across tests) | P2 | `AI-001` to `AI-003` | Planned |
| SEC-1 | Digital Student ID with dynamic QR code for afternoon school gate dispersal | P2 | `SEC-GATE-001` | Planned |
| TRN-1 | School bus routes, boarding/de-boarding pickup alerts, and live GPS tracking | P2 | `TRN-001` to `TRN-002` | Planned |
| WA-1 | Official Meta WhatsApp Cloud API gateway for verified alerts and report cards | P2 | `WA-001` to `WA-002` | Planned |

## 5. Real-world scenarios

These scenarios drive acceptance tests and edge-case design.

| Scenario | What happens in the app |
| --- | --- |
| Teacher in a classroom with no signal marks 40 students | Attendance saved locally, syncs when online; parents get alerts after sync, with a note that the time is the sync time |
| Student marked absent by mistake, parent calls the school | Teacher corrects within cut-off; parent gets a correction notice; edit is audited |
| Parent has two children in different sections, and a sibling in another school | One login, child switcher; notices and alerts grouped per child and per school |
| Parent has no smartphone | Alerts go by SMS (and later IVR); report card link opens a light web page |
| Teacher forgets to submit attendance | Admin dashboard flags it after cut-off; teacher gets an automatic reminder |
| Exam marks entered, then a re-evaluation changes one score | Published marks are locked; correction needs admin approval, creates a new version, and notifies the parent |
| Sudden closure (rain, strike) | Admin sends an urgent circular to all parents with priority delivery; delivery and unread stats shown live |
| Substitute teacher covers a period | Admin assigns the substitute; the substitute gets temporary access to that class's roster and attendance |
| Student transfers mid-year | Student is archived, history retained; a transfer certificate can be generated (Phase 2); parent access ends per policy |
| Student falls below 75% attendance | Class teacher and parent get a warning; admin sees a defaulter list |
| Parent wants a day's leave for a wedding | Leave request, teacher approval, attendance auto-marked as leave, no absence alert |
| School has 3,000 students and all parents open the app at 8 am | System scales read traffic with caching; notifications queue and fan out without delaying attendance saves |
| Shared family phone | Multiple profiles per device with quick switch and PIN lock |
| Parent changes mobile number | Re-verification with old-number OTP or school admin approval, to prevent takeover |

## 6. Non-functional requirements

| Area | Requirement |
| --- | --- |
| Scalability | 500 schools and 500,000 active users at launch design target; horizontal scaling of stateless services; 10x headroom without redesign |
| Peak load | 8-9 am attendance and result-publish spikes: 2,000 requests/second sustained, notifications fan-out of 100,000 messages in 10 minutes |
| Performance | API p95 under 300 ms for reads, under 500 ms for writes; app cold start under 3 s on a 2 GB RAM Android phone |
| Availability | 99.9% monthly for core APIs; planned maintenance outside 6 am-6 pm IST |
| Offline | Attendance, roster, timetable and homework readable offline; attendance and marks writable offline with sync queue |
| Data use | Low-bandwidth friendly: paginated, compressed payloads, image thumbnails; typical daily session under 2 MB |
| Platforms | Android 8.0+ (API 26+), Windows 10/11 (64-bit); tablet and desktop-responsive layouts |
| Localization | English and Hindi at launch; string externalisation for Tamil, Telugu, Marathi, Bengali and others; Indian date and number formats |
| Accessibility | WCAG 2.1 AA targets, scalable text, high contrast, screen-reader labels |
| Durability | RPO 15 min, RTO 4 h; daily backups retained 35 days, point-in-time recovery |
| Observability | Structured logs, metrics, tracing, per-tenant usage dashboards, alerting on notification failures |
| Maintainability | Single codebase for both clients, 70%+ unit test coverage on business logic, CI/CD with staged rollout |
| Data residency | All personal data stored in India-region infrastructure |

## 7. Technical architecture

Recommendation: one Flutter codebase for Android and Windows, talking to a stateless, modular-monolith backend on PostgreSQL, with an asynchronous pipeline for notifications. This is the simplest design that meets the multi-school scale target and can be split into services later where load demands it.

> Diagram: system architecture · 3 clients, gateway, backend, 4 data and provider boxes

```mermaid
flowchart TB
  A["Android app<br/>Teachers, parents, students"]
  W["Windows app<br/>Admin and staff desktops"]
  V["Light web view<br/>Report card links"]
  G["API gateway and load balancer<br/>TLS, rate limits, tenant resolution, token check"]
  subgraph B["Backend API: stateless modules, scaled horizontally"]
    C["Core<br/>Tenants, auth, roles, audit log"]
    AT["Attendance<br/>Sessions, records, offline sync"]
    AC["Academics<br/>Exams, marks, report cards"]
    M["Messaging<br/>Reminders, circulars, delivery tracking"]
    WK["Background workers<br/>Notification fan-out, report PDFs, CSV import, scheduled reminders"]
  end
  PG[("PostgreSQL<br/>RLS by school_id, monthly partitions")]
  R[("Redis<br/>Cache, sessions, job queues")]
  S[("Object storage<br/>Photos, PDFs, signed URLs")]
  X["Push and SMS<br/>FCM push, DLT SMS, external providers"]
  A --> G
  W --> G
  V --> G
  G --> B
  B --> PG
  B --> R
  B --> S
  B -.-> X
  style PG stroke-width:3px
  style X stroke-dasharray: 4 4
```

Both clients and the SMS-linked web view enter through one gateway; PostgreSQL (highlighted) holds all schools' data, isolated by row-level security. The dashed box is outside our control.

### 7.1 Frontend (Android and Windows)

- **Framework:** Flutter (Dart) with a single codebase. Android is the primary target; Windows desktop is used by admins and staff for data-heavy screens (imports, reports, timetables). The same code leaves iOS and web open later.
- **Structure:** feature modules (attendance, records, academics, messaging, admin), role-based navigation, responsive layouts for phone, tablet and desktop. State management with Riverpod; routing with go_router.
- **Offline-first:** local SQLite (Drift) cache of rosters, timetable and recent records. Writes go to an outbox table and sync in the background with idempotency keys, so a retry never duplicates attendance.
- **Push:** Firebase Cloud Messaging on Android; Windows uses in-app polling or WNS for alerts, since staff mainly need dashboards, not real-time push.
- **Low-end devices:** small APK, lazy-loaded modules, image thumbnails, release builds with tree-shaking; target under 30 MB install size.
- **Other:** i18n with ARB files (English, Hindi), secure token storage in Android Keystore and Windows Credential Locker, crash reporting and analytics (privacy-safe, no child profiling).

### 7.2 Backend

- **Style:** modular monolith with clear module boundaries (identity and tenancy, attendance, academics, messaging, records, admin). Modules talk through internal interfaces and domain events, so any one can become a separate service when it needs independent scaling (messaging is the likely first).
- **API:** REST/JSON with OpenAPI contracts, versioned (`/v1`), cursor pagination, idempotency keys on writes; generated Dart client from the spec.
- **Auth:** OTP via SMS (DLT-registered) for parents and students, email/password with optional 2FA for staff, JWT access tokens (15 min) with rotating refresh tokens; tenant and role claims in the token.
- **Jobs:** a queue (BullMQ on Redis at MVP, moving to a managed queue such as SQS/Pub/Sub or Kafka at scale) for notification fan-out, report card PDF generation, bulk import, and scheduled reminders.
- **Reports:** PDFs rendered server-side from templates (HTML to PDF), stored in object storage, delivered through short-lived signed URLs.
- **Runtime:** containers on Kubernetes or a managed container service; autoscaling on CPU and queue depth; blue-green deploys.

### 7.3 Multi-school scalability

- Every request resolves a tenant from the token; the data layer sets the tenant on the database session so RLS applies even if application code has a bug.
- Stateless API pods scale horizontally; read-heavy screens (roster, timetable, dashboards) are cached in Redis per school with event-driven invalidation.
- Attendance and notification tables are partitioned by month; old partitions move to cheaper storage.
- Per-tenant rate limits and SMS budgets stop one school from starving others (noisy-neighbour control).
- A school can be promoted to its own database or cluster without app changes if it is very large or has contractual isolation needs.
- Read replicas serve reports; analytics moves to a warehouse in Phase 2.

### 7.4 Notification pipeline

When a teacher submits attendance or publishes marks, the same database transaction writes a domain event to an outbox table. A worker reads it, resolves recipients (guardians of the affected students, their language, their devices), renders a template, and sends push. If a push is not delivered within a configurable window or the guardian has no app install, the worker sends an SMS through a DLT-registered template. Delivery, failure and read status are written back per recipient, which powers the teacher's "resend to unread" and the admin's delivery stats. Priority messages (closures, emergencies) use a separate high-priority queue.

### 7.5 Technology options and recommendation

| Layer | Recommended | Alternatives | Why |
| --- | --- | --- | --- |
| Client (Android + Windows) | Flutter | React Native (Windows via Microsoft's fork), .NET MAUI (Android + Windows) | Mature Android, stable Windows desktop, one UI codebase, strong offline and low-end device performance |
| Local storage | SQLite via Drift | Isar, Realm | Relational data, migrations, query power for rosters |
| Backend language | TypeScript on NestJS | .NET 8, Java/Spring Boot, Go | Fast MVP, large hiring pool in India, shared types with API spec; pick .NET if the team is Microsoft-centric |
| Primary DB | PostgreSQL 16 | MySQL, SQL Server | RLS for tenant isolation, partitioning, JSONB, mature managed offerings in India regions |
| Cache and queue | Redis | RabbitMQ, SQS/Pub/Sub | Simple at MVP; swap queue for a managed service at scale |
| Object storage | S3-compatible | Azure Blob, GCS | Portable across clouds |
| Push | Firebase Cloud Messaging | OneSignal | Free, reliable on Android |
| SMS | An Indian DLT-compliant gateway (e.g. MSG91, Gupshup, Twilio India) with provider failover | Single vendor | Deliverability and cost vary; abstraction layer avoids lock-in |
| Hosting | Any India-region cloud (AWS Mumbai, Azure Central India, GCP Mumbai) on Kubernetes or managed containers | On-prem | Cloud-agnostic by using containers, Terraform, and standard services |
| Observability | OpenTelemetry, Grafana/Prometheus or the cloud's native stack, Sentry | Datadog | Per-tenant metrics, alerting on notification failures |
| CI/CD | GitHub Actions or Azure DevOps, Terraform, staged rollout via Play Console tracks | n/a | Repeatable releases for both clients |

The Windows app can be distributed as an MSIX package (store or direct download) with auto-update; the Android app via Google Play with staged rollouts.

## 8. Data model and database design

**Tenancy strategy.** One shared PostgreSQL cluster with a `school_id` column on every tenant-owned table, enforced by Row-Level Security (RLS) policies keyed to the session's tenant. This gives cheap onboarding for hundreds of schools. Large or regulated schools can be moved to a dedicated database later (the "pooled to siloed" upgrade path) because all access goes through a tenant-aware data layer. Large tables (attendance, notifications, audit) are partitioned by month and hash-indexed by `school_id`.

**Core entities**

| Entity | Key fields | Notes |
| --- | --- | --- |
| School | id, name, board, timezone, languages, plan, settings (JSON) | Tenant root |
| AcademicYear, Term | school_id, start, end, is_current | One current year per school |
| User | id, mobile, email, password_hash, status | Global identity; one person, many memberships |
| Membership | user_id, school_id, role, status | Role-based access per school; enables a parent in several schools |
| Student | school_id, admission_no, name, dob, gender, photo, medical | Profile; soft-delete only |
| Guardian link | student_id, user_id, relationship, is_primary | Parent-to-child many-to-many |
| Class, Section | school_id, year_id, name | e.g. 7-A |
| Enrollment | student_id, section_id, year_id, roll_no, status | History across years |
| Subject, TeachingAssignment | section_id, subject_id, teacher_id | Who teaches what; class-teacher flag |
| AttendanceSession | section_id, date, period, taken_by, submitted_at | One per class per day or period |
| AttendanceRecord | session_id, student_id, status, note, edited_by, edited_at | Largest table; partitioned |
| Exam, ExamSubject | term_id, name, max_marks, weightage, status | Draft, published |
| Mark | exam_subject_id, student_id, score, grade, version | Versioned; locked on publish |
| ReportCard | student_id, term_id, file_key, published_at, read_at | PDF stored in object storage |
| Message | school_id, sender_id, audience, body, schedule, priority | Reminder, announcement, circular |
| MessageRecipient | message_id, user_id, channel, status, delivered_at, read_at | Delivery tracking |
| DeviceToken | user_id, platform, token | For push |
| LeaveRequest | student_id, from, to, reason, status, decided_by | Approval flow |
| Homework, Timetable | section_id, subject_id, date/day, period | MVP read-only timetable |
| AuditLog | school_id, actor, action, entity, before/after, at | Append-only |
| Consent | user_id, student_id, purpose, given_at, withdrawn_at | DPDP consent record |

**Other stores**

- **Redis** for sessions, OTP rate limits, caching of rosters and timetables, and job queues.
- **Object storage (S3-compatible)** for photos, documents, report card PDFs and attachments, served through signed URLs.
- **Search** via PostgreSQL full-text search at MVP; OpenSearch only if volume demands.
- **Analytics** replica or a warehouse (e.g. ClickHouse/BigQuery) from Phase 2 for trend analytics, so reports never load the transactional database.

## 9. Security, privacy and compliance (India)

The platform stores children's data, so privacy is a launch requirement, not a later phase. This section is product guidance, not legal advice; counsel should review it before launch.

| Area | Requirement |
| --- | --- |
| DPDP Act 2023 | Treat the school as data fiduciary (or joint fiduciary with us as processor, per contract); verifiable parental consent for children under 18; no tracking, behavioural profiling or targeted ads on children; purpose limitation; breach notification process |
| Consent and rights | Consent records per purpose; parents can view, correct and request erasure of their child's data (subject to school record-keeping duties); grievance contact in-app |
| Tenant isolation | RLS at database level, tenant ID in every token, automated cross-tenant leak tests in CI |
| Authentication | OTP with rate limits and device binding; short-lived JWT access tokens with refresh rotation; optional PIN/biometric unlock on device |
| Authorization | Role and relationship checks (a teacher sees only assigned sections; a parent only linked children); field-level rules for medical data |
| Encryption | TLS 1.2+ in transit; AES-256 at rest; secrets in a managed vault; sensitive fields (medical, ID numbers) additionally encrypted at application level |
| Audit | Append-only audit of reads on sensitive records and all writes to attendance, marks and student data |
| Data residency | India-region storage and backups; processors listed in a sub-processor register |
| Retention | Configurable per school; default: active data for enrolment plus 7 years for academic records, then archive or delete |
| Application security | OWASP ASVS checks, dependency scanning, annual third-party penetration test, certificate pinning on mobile |
| Messaging compliance | SMS via DLT-registered sender IDs and templates (TRAI); WhatsApp only with opt-in |
| Backups | Encrypted, tested restores quarterly |

## 10. Delivery roadmap, team and cost drivers

The phase lengths below are planning assumptions to be refined once the team size is fixed.

> Diagram: delivery roadmap · 4 phases with gates, phase 3 below

```mermaid
flowchart LR
  D["Discovery<br/>Weeks 1 to 6<br/>School interviews<br/>UX prototypes<br/>Architecture spike<br/>DPDP review"]
  P["MVP build<br/>Months 2 to 6<br/>Tenancy, auth, import<br/>Attendance and alerts<br/>Marks, report cards<br/>Reminders, circulars<br/>Offline sync"]
  PI["Pilot<br/>Months 6 to 8<br/>2 to 3 schools<br/>Onboarding playbook<br/>Load, security tests<br/>Fix and harden"]
  P2["Phase 2<br/>Months 9 to 14<br/>Fees and UPI<br/>Two-way chat<br/>Analytics, alerts<br/>Board report formats<br/>WhatsApp channel"]
  P3["Phase 3, month 15 onward: AI risk flags, transport, LMS integrations, enterprise SSO"]
  D -->|"gate: Stack approved"| P
  P -->|"gate: MVP complete"| PI
  PI -->|"gate: Pilot exit"| P2
  P2 -->|"gate: Scale review"| P3
  style P stroke-width:3px
```

Diamonds mark the gate that closes each phase; bands are not to scale.

**Suggested MVP team:** 1 product manager, 1 UX designer, 3 Flutter engineers, 3 backend engineers, 1 QA/automation engineer, 1 DevOps engineer (part-time), plus a school-operations lead for pilot support.

**Main cost drivers**

- SMS volume (the largest variable cost; push-first with SMS fallback and per-school caps controls it)
- Cloud hosting, object storage and database size, which grow with student count and document uploads
- School onboarding and support effort (data cleaning, training, in-person visits)
- Compliance work: legal review, penetration testing, DLT registration
- Play Store, Windows code-signing and Firebase/third-party tooling licences

## 11. Risks and open questions

| Risk | Impact | Mitigation |
| --- | --- | --- |
| Low adoption by teachers (extra work compared with paper) | Attendance data incomplete, parents lose trust | 2-tap attendance, offline support, in-school training, admin dashboard that highlights missing submissions |
| Poor connectivity and low-end phones | Failed syncs, slow screens | Offline-first design, small payloads, test on 2 GB RAM devices |
| SMS cost and deliverability (DLT template approvals) | Budget overruns, missed alerts | Push-first, provider failover, per-school caps, early DLT registration |
| Cross-tenant data leak | Severe legal and reputational harm | RLS, tenant-aware data layer, automated isolation tests, pen tests |
| Children's data compliance (DPDP) | Fines, blocked onboarding | Consent records, data-minimisation, legal review, India-region storage |
| Messy school data at onboarding | Slow go-live | Import validation with dry-run, onboarding playbook, support team |
| Flutter Windows gaps (printing, peripherals) | Admin workflow friction | Spike in Discovery; fall back to a web admin portal for heavy screens |
| Parents impersonating or sharing accounts | Wrong child's data exposed | OTP re-verification, admin-approved number changes, device binding |

**Open questions**

- [ ] Which boards and grading schemes must be supported at launch (CBSE, ICSE, state boards)?
- [ ] Is the pilot a single school group, or independent schools with different processes?
- [ ] Is the business model per-student subscription, per-school licence, or free with paid add-ons (fees, SMS)?
- [ ] Should admins use only the Windows app, or also need a browser-based admin portal?
- [ ] Are there existing student data sources (ERP, Excel, government portals such as UDISE+) to integrate with?
- [ ] Which languages beyond English and Hindi are needed for the pilot?
- [ ] Is a team already in place, and does it have a preferred backend language (TypeScript, .NET, Java)?

## 12. Budget for a learning-first build (in rupees)

You can build and learn the whole MVP for about ₹0 per month; real spend starts only when you publish to Google Play or send real SMS to parents. Figures use ₹95 per US dollar (recent quotes range from about ₹95 to ₹97) and come from vendor pages and third-party guides found in October 2026, so confirm each on the vendor's own pricing page before paying.

**Learning stack.** Same architecture as Section 7, but on managed free tiers: Flutter app, a NestJS API on Render, and Supabase (PostgreSQL with row-level security, plus auth and file storage) instead of self-hosted PostgreSQL, Redis and object storage. Swapping to a self-hosted setup later changes configuration, not the design.

### Tool-wise budget

| Tool | Purpose | Learning phase | Small real pilot (1 school) | Notes |
| --- | --- | --- | --- | --- |
| Flutter SDK, Dart, VS Code, Android Studio, Git, Postman | Build and test both apps | ₹0 | ₹0 | Free; Android emulator and Windows desktop build run on your laptop |
| GitHub (free plan) | Code hosting, CI | ₹0 | ₹0 | Free private repos and basic Actions minutes |
| Supabase | Database, auth, file storage | ₹0 (Free plan) | ₹0 to ₹2,375/month (Pro, $25) | Free: 2 projects, about 500 MB database, pauses after 1 week of inactivity. Pro removes pausing and adds more storage and users |
| Render | Host the NestJS API | ₹0 (Free web service) | about ₹665/month ($7 paid instance) | Free instance sleeps after 15 minutes idle and takes 30 to 60 seconds to wake; paid keeps it awake |
| Firebase Cloud Messaging | Push notifications to Android | ₹0 | ₹0 | No per-message charge |
| Google Play Console | Publish the Android app | ₹0 (share the APK directly) | about ₹2,375 one-time ($25) | One-time, no yearly renewal; needed only to publish on Play |
| Microsoft Store | Publish the Windows app | ₹0 | ₹0 | Individual registration is now free; or share an installer directly. A code-signing certificate for direct installers is a separate paid item I did not price |
| SMS gateway (e.g. MSG91) | OTP and absence alerts | ₹0 (use email login or Supabase test phone numbers) | about ₹500/month | Reported ₹0.16 to ₹0.25 per SMS plus 18% GST; assumes about 1,250 alerts and 500 OTPs a month. Providers may require a minimum credit purchase |
| DLT registration (India) | Legal requirement for commercial SMS | ₹0 (not needed without real SMS) | about ₹5,900 one-time | Reported entity fee of ₹5,000 plus GST; header and template fees vary by operator; renews yearly per some sources |
| Domain name (.in) | Web link for report cards | ₹0 | about ₹200 to ₹900/year | Promo first-year prices are low; renewal is usually higher |
| AI coding assistant (optional) | Faster learning and coding | your existing plan | your existing plan | Not priced here |

### Totals

| Scenario | One-time | Monthly |
| --- | --- | --- |
| A. Pure learning: laptop, free tiers, share APK directly | ₹0 | ₹0 |
| B. Public test: Play Store listing, domain, free tiers | about ₹2,600 to ₹3,300 | ₹0 to ₹665 |
| C. Real pilot with one school, real SMS, no sleeping or pausing | about ₹8,500 to ₹9,200 (Play, DLT, domain) | about ₹3,500 (Render, Supabase Pro, SMS) |

### How to keep it cheap

- Build Phase 1 (tenancy, attendance, marks, report cards) entirely in Scenario A, with email login and push only; add SMS last.
- Keep SMS as a fallback, not the default; push costs nothing.
- Delay the Play Console fee and DLT registration until a real school is ready to try it.
- Stay on free tiers, and pay for Render or Supabase only if the sleeping API or the one-week pause blocks a demo.
- Skip Kubernetes, Redis and a separate queue until load needs them; the MVP can run jobs inside the API.

### Sources (search results, not verified on vendor pages)

- [Google Play Console help: registration fee](https://support.google.com/googleplay/android-developer/answer/6112435?hl=en)
- [Microsoft Windows Developer blog: free individual registration](https://blogs.windows.com/windowsdeveloper/2025/09/10/free-developer-registration-for-individual-developers-on-microsoft-store/)
- [Supabase pricing](https://supabase.com/pricing.md)
- [Render: platforms with a real free tier, 2026](https://render.com/articles/platforms-with-a-real-free-tier-for-developers-in-2026.md)
- [Firebase pricing guide (Magora)](https://magora-systems.com/firebase-pricing/)
- [Bulk SMS price in India, 2026 (RichAutomate)](https://richautomate.in/blog/bulk-sms-price-india-2026-vs-whatsapp)
- [DLT registration charges (SMSGatewayHub)](https://crm.smsgatewayhub.com/knowledge-base/article/dlt-registration-charges-cost-breakdown-in-india)
- [USD to INR rate (Pluang)](https://pluang.com/en/tools/currency-converter/usd-inr)
- [.in domain pricing in India (GoDaddy offer, 2026)](https://zoutons.com/news/godaddy-in-domain-offer-may-2026)
