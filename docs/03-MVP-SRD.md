# School Management App: MVP SRD

2026-10-28 · Mohit Kumar

## 1. Introduction

This SRD specifies the testable software requirements for the MVP of a multi-tenant School Management platform for Indian K-12 schools, delivered as an ASP.NET Core (.NET 10) backend and a Flutter client for Android and Windows. It is the contract between the MVP PRD (what and why) and the MVP HLD (how), and is written so that independent development and QA agents can implement and verify each requirement without further clarification.

**Scope (MVP).** Tenancy and school onboarding with CSV import; authentication and role-based access; attendance (daily and period-wise, offline, parent absence alerts, cut-off, audited edits, reports); student records, guardian linking and consent; exams and marks workflow with report card PDFs; reminders, announcements and circulars with push then SMS fallback; admin dashboard; audit log; platform super-admin console. Out of scope: fees and payments, two-way chat, timetable management, homework, leave workflow, transport, analytics warehouse, iOS and web clients.

**Requirement conventions**

- ID format: `<MODULE>-<NNN>` with modules TEN, AUTH, ATT, STU, ACA, COM, ADM, PLT, then NFR-, DPDP-, DLT- for cross-cutting. IDs are stable; retired IDs are never reused.
- Wording: "shall" = mandatory and testable. Each requirement has one verifiable outcome.
- Priority: Must = required for pilot go-live; Should = required for general release but may slip behind a Must.
- Acceptance criteria use Given/When/Then in compressed form (G/W/T).
- Source: the PRD module the requirement derives from (TEN, AUTH, ATT, STU, ACA, COM, ADM, PLT keep the PRD IDs as their base).

**Definitions**

| Term | Meaning |
|---|---|
| Tenant / School | One school; the unit of data isolation. Identified by `tenant_id` (UUID) |
| Membership | A user's role within one school |
| Guardian | A parent or guardian record linked to one or more students in a school |
| Session (attendance) | One attendance roll for a section on a date (and period, if period-wise) |
| Cut-off | School-configured time after which teachers cannot edit attendance (default 11:00 local) |
| Outbox | Transactional table of events and pending operations processed asynchronously |
| Op | A client-generated offline write with a UUIDv7 `op_id` used as idempotency key |
| DLT | TRAI Distributed Ledger Technology registry for commercial SMS |
| DPDP | Digital Personal Data Protection Act, 2023 (India) |
| RLS | PostgreSQL Row-Level Security |

**References:** School Management App MVP PRD; MVP HLD; OpenAPI contract `openapi/v1.json` (source of truth for API shapes); DPDP Act 2023; TRAI TCCCPR 2018 (DLT).

## 2. System context and constraints

**Actors**

| Actor | Description | Primary client |
|---|---|---|
| Platform Admin | Operator of the platform; manages tenants, plan limits, SMS credits; cannot read school student data by default | Windows app / back-office |
| School Admin | Principal and office staff of one school | Windows app, Android |
| Teacher | Class and subject teacher | Android (primary), Windows |
| Parent / Guardian | Linked to one or more students, possibly across schools | Android |
| Student | Grade 6 and above, read-only access | Android |

**External systems**

| System | Purpose | Interface |
|---|---|---|
| Firebase Cloud Messaging | Push to Android | FCM HTTP v1 via Firebase Admin SDK |
| SMS gateway (DLT-compliant, behind `ISmsGateway`) | OTP and fallback alerts | HTTPS API plus delivery-receipt (DLR) webhook |
| Object storage (S3-compatible / Azure Blob) | Photos, documents, report card PDFs, import files | Pre-signed URLs, 5-minute expiry |
| Email provider (SMTP/API) | Staff password reset and admin notices | HTTPS/SMTP |

**Design constraints**

- C1. Backend is ASP.NET Core on .NET 10 LTS, modular monolith, PostgreSQL 16 with RLS; client is Flutter (Android 8.0+ API 26, Windows 10/11 64-bit).
- C2. All personal data, backups and logs are stored in India regions.
- C3. Design target: 500 schools, 500,000 users, 10x headroom without redesign. MVP launch capacity: 20 schools.
- C4. Android clients must run on 2 GB RAM devices and unreliable networks.
- C5. The API is the only integration surface; the OpenAPI document is the contract and breaking changes fail CI.
- C6. Academic year runs April to March; all school dates are in IST (Asia/Kolkata) unless a school sets another time zone.

**Assumptions**

- A1. Each school provides student and guardian data as CSV or Excel for import.
- A2. Every guardian has a mobile number; email is optional.
- A3. Schools complete TRAI DLT registration (or the platform provides a shared principal entity) before real SMS is sent.
- A4. Average school size is 1,000 students and 2,000 guardians; peak load is 08:00 to 09:30 IST.

## 3. Role and permission matrix

Permissions are code-defined strings mapped from roles (no custom roles in MVP). Resource scope: Teacher = assigned sections and subjects; Parent = linked children only; Student = self only. A request outside scope returns 404, never 403, so existence does not leak.

| Capability (permission) | Platform Admin | School Admin | Teacher | Parent | Student |
|---|---|---|---|---|---|
| Create/suspend schools, set plan limits (`platform.schools.manage`) | Yes | No | No | No | No |
| Manage SMS credits and caps (`platform.sms.manage`) | Yes | View own | No | No | No |
| School settings, academic year, classes, sections, subjects (`school.settings.manage`) | No | Yes | No | No | No |
| CSV import (`import.run`) | No | Yes | No | No | No |
| Create/edit students, guardians, staff (`records.write`) | No | Yes | No | No | No |
| View student profile (`records.read`) | No | All | Assigned sections | Own children | Self (limited) |
| View sensitive fields: medical notes (`records.sensitive.read`) | No | Yes (audited) | Class teacher only (audited) | Own children | No |
| Mark attendance (`attendance.mark`) | No | Yes | Assigned sections, before cut-off | No | No |
| Edit attendance after cut-off (`attendance.edit.afterCutoff`) | No | Yes, reason required | Request only | No | No |
| View attendance (`attendance.read`) | No | All | Assigned sections | Own children | Self |
| Attendance reports and export (`attendance.report`) | No | All | Assigned sections | No | No |
| Create exams and grade scales (`exams.manage`) | No | Yes | No | No | No |
| Enter marks (`marks.enter`) | No | No | Assigned subject-sections, draft only | No | No |
| Submit marks (`marks.submit`) | No | No | Yes | No | No |
| Approve and publish marks (`marks.approve`, `marks.publish`) | No | Yes | Class teacher (approve only, if enabled) | No | No |
| Reopen published marks (`marks.reopen`) | No | Yes, reason required | No | No | No |
| View published marks and report cards (`marks.read`) | No | All | Assigned sections | Own children | Self |
| Send reminder to own sections (`messages.send.section`) | No | Yes | Yes | No | No |
| Send school-wide or role-wide circular (`messages.send.school`) | No | Yes | No | No | No |
| View delivery and read status (`messages.stats`) | No | All | Own messages | No | No |
| Read inbox and acknowledge (`inbox.read`) | No | Yes | Yes | Yes | Yes |
| Admin dashboard (`dashboard.read`) | Platform aggregates only | Yes | Own sections summary | No | No |
| View audit log (`audit.read`) | Platform events only | Yes | No | No | No |
| Manage consents and data requests (`consent.manage`) | No | Yes | No | Own and children | No |
| Manage own device sessions (`devices.manage`) | Yes | Yes | Yes | Yes | Yes |

## 4. Functional requirements

Every module requirement is a testable "shall" statement. Common error handling: failures return RFC 7807 `application/problem+json` with a stable `code`; clients key on `code`, not text. Cross-tenant or out-of-scope resource access returns 404.

### 4.1 Tenancy, onboarding and import (TEN)

| ID | Requirement | Pri | Acceptance criteria |
|---|---|---|---|
| TEN-001 | The system shall store every tenant-owned row with a `tenant_id` and enforce isolation with PostgreSQL FORCE ROW LEVEL SECURITY using a fail-closed policy | Must | G: two tenants seeded. W: tenant A session queries any tenant table for B's rows. T: zero rows returned; with no tenant set, every table returns zero rows |
| TEN-002 | The system shall let a Platform Admin create a school with name, board, time zone, languages, plan limits (max students, SMS cap) and an initial School Admin invitation | Must | G: Platform Admin. W: submits valid school. T: school created, invite sent by email or SMS, audit entry written |
| TEN-003 | The system shall let a School Admin define academic years (April to March default), terms, classes, sections and subjects, with exactly one current academic year | Must | G: current year exists. W: Admin marks another year current. T: previous year becomes non-current atomically |
| TEN-004 | The system shall allow School Admin to configure per-school settings: attendance mode (daily or period-wise), cut-off time (default 11:00), grading scheme, SMS fallback on/off, and supported languages | Must | G: settings saved. W: teacher marks attendance. T: behaviour follows the saved mode and cut-off |
| TEN-005 | The system shall import students, guardians, staff and class assignments from CSV (UTF-8 or Windows-1252) or XLSX up to 5,000 rows per file using the published templates | Must | G: valid 1,000-row file. W: Admin uploads. T: dry-run report in 10 s or less, then commit creates all rows |
| TEN-006 | The system shall validate imports in a dry-run and report per-row errors (row number, column, code, message) without writing data; commit is allowed only after a dry-run with zero blocking errors | Must | G: file with 3 bad rows. W: dry-run. T: 3 errors listed; commit button disabled until fixed or bad rows excluded |
| TEN-007 | The system shall make imports idempotent by admission number and guardian mobile, so re-uploading the same file updates rather than duplicates records | Must | G: file imported once. W: same file imported again. T: zero new rows, updates only where values differ |
| TEN-008 | The system shall neutralise spreadsheet formula injection by escaping cells starting with `=`, `+`, `-`, `@` on import and export | Must | G: cell `=HYPERLINK(...)`. W: imported then exported. T: exported as text with leading apostrophe |
| TEN-009 | The system shall perform year-end promotion of students to the next class and section with history preserved | Should | G: new year created. W: Admin runs promotion with a mapping. T: enrollments created for new year; prior enrollments retained |
| TEN-010 | The system shall enforce plan limits (max active students) and reject creation beyond the limit with code `PLAN_LIMIT_REACHED` | Should | G: limit 500, 500 active. W: Admin adds student. T: 409 with code |

### 4.2 Authentication and authorization (AUTH)

| ID | Requirement | Pri | Acceptance criteria |
|---|---|---|---|
| AUTH-001 | The system shall authenticate parents and students by mobile number and a 6-digit OTP valid for 5 minutes with at most 5 verification attempts | Must | G: OTP issued. W: 6th wrong attempt or after 5 min. T: challenge invalid, code `OTP_EXPIRED` or `OTP_LOCKED` |
| AUTH-002 | The system shall store OTPs only as salted HMAC-SHA256 hashes and never log OTP values or full mobile numbers | Must | G: OTP issued. W: DB and logs inspected. T: no plaintext OTP; mobile masked in logs |
| AUTH-003 | The system shall limit OTP requests to 3 per mobile per 15 minutes, 10 per mobile per hour, 20 per IP per hour, with a 60-second resend cooldown, and respond identically for unknown and known numbers | Must | G: 4th request in 15 min. W: sent. T: 429 `RATE_LIMITED` with Retry-After; unknown number gets same 200 response shape |
| AUTH-004 | The system shall authenticate staff by email and Argon2id-hashed password with lockout after 5 failed attempts (15-minute exponential backoff) and email-based password reset with a single-use token valid for 30 minutes | Must | G: 5 wrong passwords. W: 6th attempt. T: 423 `ACCOUNT_LOCKED`; reset token usable once |
| AUTH-005 | The system shall issue access tokens valid for 15 minutes (ES256 or RS256) with claims `sub`, `sid`, `role`, `mid`, `dev`, `ver` and no personal data | Must | G: login. W: token decoded. T: claims present, no name, mobile or email |
| AUTH-006 | The system shall issue opaque 256-bit refresh tokens stored hashed, rotated on every use, valid 30 days sliding (90 days on mobile), and revoke the whole token family on reuse of a rotated token | Must | G: refresh token R1 used to get R2. W: R1 presented again. T: family revoked, 401 `TOKEN_REUSED`; a 10-second grace window allows one retry of the same request |
| AUTH-007 | The system shall support one user holding memberships in multiple schools and let the user switch school via `POST /auth/switch-school`, issuing a token scoped to one school | Must | G: parent with 2 memberships. W: switches. T: new token has the other `sid`; previous school's data not returned |
| AUTH-008 | The system shall let users list and revoke their device sessions, and a revoked session shall fail the next refresh | Must | G: two devices. W: user revokes one. T: that device gets 401 on next call after token expiry (15 min or less) |
| AUTH-009 | The system shall bump a permission version (`ver`) on role or membership change and force token refresh when the version differs | Should | G: Admin removes teacher role. W: teacher's next request. T: 401 `TOKEN_STALE`; refreshed token reflects the change within 1 request |
| AUTH-010 | The system shall evaluate authorization by permission string and resource scope (assigned sections for teachers, linked children for parents, self for students) on every endpoint | Must | G: teacher of 7A. W: requests 8B roster. T: 404 |
| AUTH-011 | The system shall require re-verification (OTP to the old number, or School Admin approval) when a guardian changes mobile number | Should | G: guardian number change. W: submitted without verification. T: change pending until approved |
| AUTH-012 | The system shall allow multiple profiles on one device with quick switch and an optional 4-6 digit app PIN | Should | G: two linked children's parents on one phone. W: switch profile. T: no re-login needed; PIN required after 5 minutes in background if enabled |

### 4.3 Attendance (ATT)

Statuses: P (present), A (absent), L (late), H (half day), plus Leave-approved (V, set by an Admin only in MVP). Default for every student when a session opens is P.

| ID | Requirement | Pri | Acceptance criteria |
|---|---|---|---|
| ATT-001 | The system shall let a teacher open an attendance session for an assigned section and date (daily mode) or section, date and period (period mode), with exactly one session per (tenant, section, date, period) | Must | G: session exists. W: second session for same key. T: existing session returned, no duplicate |
| ATT-002 | The system shall display the roster with all students defaulted to Present and allow marking P, A, L, H in two taps or fewer per exception | Must | G: 40-student roster. W: teacher marks 3 absent. T: submission needs 3 interactions plus one Submit |
| ATT-003 | The system shall let a teacher complete a 40-student roster submission in 2 minutes or less on a reference 2 GB Android device | Should | G: reference device. W: timed scripted run. T: 120 s or less end to end |
| ATT-004 | The system shall allow attendance to be marked and submitted offline and queue it in a local outbox with a client-generated UUIDv7 `op_id` per operation | Must | G: airplane mode. W: teacher submits. T: UI shows "Saved, not synced"; op persisted in encrypted local DB |
| ATT-005 | The system shall sync queued ops automatically on connectivity change, app foreground and every 15 minutes, in batches of at most 100 ops and about 200 KB gzip-compressed | Must | G: 250 queued ops. W: online. T: 3 requests (100, 100, 50), all acknowledged |
| ATT-006 | The system shall process each sync op idempotently using `op_id` (stored 30 days) and return a per-op result of `applied`, `duplicate`, `rejected(reason)` or `conflict(serverState)`; a batch shall never be all-or-nothing | Must | G: same batch sent twice. W: second send. T: all ops `duplicate`, no data change |
| ATT-007 | The system shall resolve conflicting edits per student by latest `client_marked_at` (clamped to server receive time plus or minus 24 hours using the server-time offset), then by role precedence (Admin over Teacher) | Must | G: two teachers' edits for one student. W: both sync. T: later timestamp wins; both recorded in audit |
| ATT-008 | The system shall reject teacher edits after the school's cut-off with code `ATTENDANCE_CUTOFF_PASSED` and shall create an edit request routed to the School Admin | Must | G: cut-off 11:00, time 11:05. W: teacher edits. T: rejected; request visible to Admin |
| ATT-009 | The system shall let a School Admin edit attendance at any time with a mandatory reason of at least 5 characters | Must | G: Admin edit without reason. W: submit. T: 422 `REASON_REQUIRED` |
| ATT-010 | The system shall append an immutable audit row (old value, new value, actor, reason, timestamp, device) for every attendance change | Must | G: edit. W: audit queried. T: row present; DB role cannot UPDATE or DELETE audit |
| ATT-011 | The system shall emit an `AbsenceRecorded` event in the same transaction as submission for each student marked A, and the Messaging module shall send a push to all linked guardians within 5 minutes of server receipt for 95% of events | Must | G: 100 absences submitted. W: measured at p95. T: 95 or more delivered (push) or SMS-sent within 300 s |
| ATT-012 | The system shall send an SMS fallback if the push delivery receipt has not arrived 3 minutes after dispatch, or the guardian has no active device token, subject to the school's SMS cap | Must | G: guardian with no app. W: absence submitted. T: SMS queued immediately; for app users SMS sent at T+3 min if no ack |
| ATT-013 | The system shall deduplicate absence alerts per (student, date, period) so resubmission or sync retry does not notify twice, and shall send a correction notice if a recorded absence is changed to present | Must | G: absence sent, then corrected. W: edit saved. T: one alert, one correction notice, no repeats |
| ATT-014 | The system shall flag sessions not submitted by the cut-off on the Admin dashboard and send the assigned teacher a reminder push | Must | G: section unsubmitted at 11:00. W: cut-off job runs. T: dashboard lists section; teacher receives reminder within 5 min |
| ATT-015 | The system shall provide student, section and monthly reports with attendance percentage, and a defaulter list below a configurable threshold (default 75%), exportable to XLSX and PDF | Must | G: month of data. W: report requested for 1,000 students. T: result in 5 s or less at p95 |
| ATT-016 | The system shall let guardians and students view attendance for the last 60 days (cached offline) and the monthly percentage | Must | G: parent opens child. W: offline. T: cached 60 days shown with last-synced time |
| ATT-017 | The system shall record staff attendance and leave approval | Should | G: staff leave request. W: Admin approves. T: status updated, audit written |
| ATT-018 | The system shall warn the teacher and guardian when a student's attendance falls below the threshold | Should | G: 74.9%. W: nightly job. T: one warning per month per student |

### 4.4 Student records and consent (STU)

| ID | Requirement | Pri | Acceptance criteria |
|---|---|---|---|
| STU-001 | The system shall store a student profile with admission number (unique per tenant), name, date of birth, gender, section, roll number, photo, address and previous school | Must | G: duplicate admission number. W: create. T: 409 `ADMISSION_NO_EXISTS` |
| STU-002 | The system shall link guardians to students with relationship, primary-contact flag and pick-up permission; a guardian may be linked to multiple students | Must | G: guardian with 2 children. W: linked. T: both appear in guardian's child list |
| STU-003 | The system shall match a guardian's user account by mobile number so that one login sees all linked children across schools | Must | G: same mobile in 2 schools. W: guardian logs in. T: two memberships, child switcher shows both |
| STU-004 | The system shall store medical notes, disability and government ID references in a separate sensitive table with field-level AES-256-GCM encryption using Key Vault-wrapped data keys, and shall never store a full Aadhaar number | Must | G: DB dump. W: inspected. T: sensitive columns are ciphertext; Aadhaar limited to last 4 digits or masked reference |
| STU-005 | The system shall log every read of sensitive fields (actor, student, time) in the audit log | Must | G: teacher opens medical notes. W: audit queried. T: read event recorded |
| STU-006 | The system shall support search and filter of students by name, admission number, class and section with results in 1 s or less at p95 for 5,000 students | Must | G: 5,000 students. W: prefix search. T: p95 1 s or less |
| STU-007 | The system shall soft-delete students, staff and guardians (`deleted_at`) and never hard-delete attendance or marks | Must | G: student transferred out. W: deleted. T: history retained, student hidden from active lists |
| STU-008 | The system shall maintain enrollment history per academic year including section changes and transfers | Should | G: section change. W: saved. T: previous enrollment end-dated, new one active |
| STU-009 | The system shall show a versioned privacy notice (English and Hindi) at first guardian login and record verifiable parental consent per purpose (service delivery, notifications, photo use) with version, timestamp and evidence | Must | G: first login. W: guardian accepts. T: `consent_record` rows per purpose; app unusable for that child until service-delivery consent is given |
| STU-010 | The system shall let a guardian withdraw a consent in the app and shall stop the related processing (notifications, photo display) within 24 hours | Must | G: photo consent withdrawn. W: next day. T: photo no longer shown to other users |
| STU-011 | The system shall provide a documents store (birth certificate, ID, transfer certificate) with private storage, file type allow-list (PDF, JPG, PNG), 5 MB limit and malware scan | Should | G: .exe upload. W: attempted. T: rejected `FILE_TYPE_NOT_ALLOWED` |

### 4.5 Academics: exams, marks and report cards (ACA)

Mark sheet states: `draft` then `submitted` then `approved` then `published`. Transitions are one-way except Admin `reopen`, which creates a new version.

| ID | Requirement | Pri | Acceptance criteria |
|---|---|---|---|
| ACA-001 | The system shall let a School Admin configure subjects per class, terms, exams with max marks and weightage, and a grading scale (marks, letter grade or grade points) | Must | G: exam with 80 max marks. W: teacher enters 85. T: 422 `MARKS_OUT_OF_RANGE` |
| ACA-002 | The system shall let a teacher enter marks for assigned subject-sections through a grid, including absent (AB) and exempt (EX) markers, and by XLSX upload using a template | Must | G: 40 rows uploaded. W: validated. T: row errors listed; valid rows saved as draft |
| ACA-003 | The system shall allow marks entry offline in `draft` state and sync using versioned entries with `base_version` optimistic concurrency | Must | G: two devices edit same cell. W: both sync. T: second gets `conflict(serverState)` and a resolve screen |
| ACA-004 | The system shall enforce the workflow draft, submitted, approved, published, with permission checks per transition and an audit entry per transition | Must | G: teacher tries to publish. W: request. T: 404 (out of scope) or 422 `INVALID_TRANSITION` |
| ACA-005 | The system shall make submitted, approved and published sheets read-only; editing requires Admin reopen with a reason, which creates a new `mark_entry_version` and returns the sheet to `draft` | Must | G: published sheet. W: Admin reopens. T: version incremented; prior versions retained; guardians notified of the correction after republish |
| ACA-006 | The system shall compute totals, percentage, grade and class rank (optional per school) deterministically from the grading scale | Must | G: fixed dataset. W: report computed. T: output equals the golden file for 20 cases |
| ACA-007 | The system shall generate a report card PDF per student per term with school branding, marks, grades, attendance summary and remarks, rendered in English or Hindi with Devanagari conjuncts correct, in 10 s or less per PDF, and store it privately | Must | G: published term. W: generation job for 1 student. T: PDF in storage in 10 s or less; visual check on Hindi golden |
| ACA-008 | The system shall generate all report cards for a section of 60 students asynchronously in 5 minutes or less and show progress to the Admin | Must | G: section of 60. W: batch run. T: complete in 5 min or less; failures listed with retry |
| ACA-009 | The system shall notify linked guardians on publish with a push (and SMS fallback if enabled) that contains no marks or grades in the text, and shall deliver the PDF through a short-lived signed URL (5 minutes) after authentication | Must | G: publish. W: push inspected. T: text is "Report card available for {child}"; PDF URL expires in 5 min |
| ACA-010 | The system shall record a read receipt when a guardian opens a report card | Should | G: guardian opens. W: receipt posted. T: `read_at` stored and visible to Admin |
| ACA-011 | The system shall show students and guardians published marks per exam and a subject-wise trend across exams, cached for offline viewing (metadata only; PDFs on demand) | Should | G: 3 exams published. W: parent opens. T: trend chart renders offline |
| ACA-012 | The system shall apply `FLAG_SECURE` to report card screens on Android to block screenshots | Should | G: Android build. W: screenshot attempted on report card. T: blocked |

### 4.6 Communication: reminders, announcements, circulars (COM)

| ID | Requirement | Pri | Acceptance criteria |
|---|---|---|---|
| COM-001 | The system shall let a teacher send a reminder to a student, a section, or selected guardians of their assigned sections, with title (80 chars) and body (500 chars) | Must | G: teacher of 7A. W: sends to 7A. T: delivery rows created for all linked guardians and students; send to 8B returns 404 |
| COM-002 | The system shall let a School Admin send an announcement or circular to the whole school, a class, a section, or a role, with up to 3 attachments (PDF or image, 5 MB each) | Must | G: Admin. W: sends to all guardians. T: fan-out completes for 2,000 recipients in 5 minutes or less |
| COM-003 | The system shall support scheduling a message at a future date and time and recurring reminders (daily, weekly) until an end date | Must | G: scheduled for tomorrow 08:00. W: time arrives. T: dispatched within 60 s of schedule; cancel before send prevents dispatch |
| COM-004 | The system shall resolve audiences at dispatch time into one delivery row per recipient per channel, in pages of 1,000, using `INSERT ... ON CONFLICT DO NOTHING` on `dedupe_key = hash(notification_id, recipient, channel)` | Must | G: dispatch job retried. W: re-run. T: no duplicate deliveries |
| COM-005 | The system shall dispatch push first via FCM in batches of 500 using the `critical`, `default` and `bulk` queues, with OTP and absence alerts always on `critical` | Must | G: bulk circular running. W: absence alert triggered. T: alert latency unaffected (p95 within 5 min) |
| COM-006 | The system shall fall back to SMS for circulars and reminders only when the school has enabled fallback, the recipient has not read the message within 30 minutes, and budget remains | Should | G: fallback on. W: 30 min unread. T: SMS sent once per recipient |
| COM-007 | The system shall send SMS only through pre-registered DLT templates with variables; free text shall be sent as a generic approved template (for example "New circular from {school}. Open the app.") | Must | G: free-text circular. W: SMS sent. T: body equals registered template with variables only |
| COM-008 | The system shall enforce a monthly per-school SMS cap by atomic ledger update, reserve capacity for OTP and critical alerts, and alert the School Admin at 80% usage | Must | G: cap reached by circulars. W: absence alert SMS. T: sent from reserved allowance; circular SMS blocked with `SMS_CAP_REACHED` |
| COM-009 | The system shall retry failed deliveries with backoff of 30 s, 2 min, 10 min, 30 min and 2 h (5 attempts) and then mark them `dead` with an error code visible to the Admin | Must | G: gateway down. W: 5 attempts fail. T: status `dead`, shown in dashboard |
| COM-010 | The system shall remove a device token immediately when FCM returns UNREGISTERED | Must | G: uninstalled app. W: FCM error. T: token deleted; next alert goes by SMS |
| COM-011 | The system shall record delivery status via client ack (`POST /deliveries/{id}/ack`) and SMS DLR webhooks (signature or IP allow-list verified) and read status via `POST /notifications/{id}/read` | Must | G: DLR callback. W: received. T: delivery updated; invalid signature returns 401 |
| COM-012 | The system shall show senders per-message stats (sent, delivered, read, failed) and a "resend to unread" action | Should | G: message with 100 recipients. W: Admin opens stats. T: counts match delivery rows; resend targets unread only |
| COM-013 | The system shall provide an in-app inbox for guardians, students and staff with unread count, 90-day history and acknowledge actions (yes/no) on circulars that request it | Should | G: circular with consent request. W: parent answers yes. T: response stored and visible to sender |
| COM-014 | The system shall allow parents to choose notification language (English or Hindi) and use the template in that language | Should | G: parent prefers Hindi. W: alert sent. T: Hindi template used |

### 4.7 Admin dashboard and audit (ADM)

| ID | Requirement | Pri | Acceptance criteria |
|---|---|---|---|
| ADM-001 | The system shall show School Admins a dashboard with today's attendance percentage, absent students, sections not yet submitted, unpublished mark sheets, and message delivery stats, loading in 2 s or less at p95 (cached up to 60 s) | Must | G: 1,000 students. W: dashboard opened. T: p95 2 s or less; figures match source tables |
| ADM-002 | The system shall let Admins assign teachers to class-section-subject combinations and designate a class teacher per section | Must | G: assignment saved. W: teacher logs in. T: sees only assigned sections |
| ADM-003 | The system shall provide a substitute-access grant that gives a named teacher temporary access to one section for a date range | Should | G: grant 1 day. W: next day. T: access removed automatically |
| ADM-004 | The system shall write an append-only audit entry (actor, role, action, entity, before and after JSON, IP, device, correlation id) for all writes to attendance, marks, student data, settings and roles, and for logins, exports and sensitive reads | Must | G: any write. W: audit queried. T: entry present; `school_app` DB role has INSERT and SELECT only |
| ADM-005 | The system shall let Admins search and filter the audit log by actor, entity, action and date range and export results | Should | G: filter by student. W: queried. T: results in 3 s or less for 1 million rows |
| ADM-006 | The system shall let an Admin request a school-level data export (students, attendance, marks) as XLSX or CSV | Should | G: request. W: job completes. T: file available via signed URL for 24 h |
| ADM-007 | The system shall retain audit entries for 3 years (configurable by policy) before archival | Should | G: policy set. W: retention job runs. T: older partitions archived, not deleted early |

### 4.8 Platform console (PLT)

| ID | Requirement | Pri | Acceptance criteria |
|---|---|---|---|
| PLT-001 | The system shall provide Platform Admins a console (under `/platform/*`) listing schools with status, student count, active users, SMS usage and last activity | Must | G: 20 schools. W: console opened. T: all listed with aggregates only, no student data |
| PLT-002 | The system shall let Platform Admins suspend or reactivate a school; a suspended school's users shall receive `TENANT_SUSPENDED` on all calls except export | Must | G: school suspended. W: teacher calls API. T: 403-equivalent problem with code `TENANT_SUSPENDED` |
| PLT-003 | The system shall let Platform Admins set and top up per-school SMS caps and plan limits | Must | G: cap changed. W: SMS sent beyond old cap. T: new cap applies immediately |
| PLT-004 | The system shall support school impersonation only via a time-boxed token (30 minutes maximum) with a mandatory reason, shown as a banner, and fully audited | Should | G: support case. W: impersonation started. T: audit entry with reason; token expires in 30 min |
| PLT-005 | The system shall let Platform Admins toggle per-school feature flags | Should | G: flag off. W: feature used. T: endpoint returns `FEATURE_DISABLED` |
| PLT-006 | The system shall limit cross-tenant database access to a whitelisted `ISystemScope` using a bypass role, with an audit entry per use | Must | G: architecture test. W: CI. T: only whitelisted classes reference the scope; use writes audit |

## 5. External interface requirements

| ID | Requirement | Pri | Acceptance criteria |
|---|---|---|---|
| INT-001 | The system shall expose a REST/JSON API under `/api/v1`, documented by an OpenAPI 3 file committed at `openapi/v1.json`; CI shall fail on breaking changes (oasdiff) | Must | G: field removed in PR. W: CI runs. T: build fails |
| INT-002 | The API shall use camelCase JSON, ISO-8601 dates, string enums, UUID identifiers, keyset pagination (`cursor`, `limit` default 50, max 200) and RFC 7807 errors with stable `code` and `traceId` | Must | G: list endpoint. W: called. T: `{items, nextCursor}` envelope; errors are problem+json |
| INT-003 | The API shall require an `Idempotency-Key` header on resource-creating POSTs (results stored 24 h) and support `ETag` and `If-Match` on mutable resources, returning 412 on mismatch | Must | G: same key twice. W: POST. T: second call returns first result |
| INT-004 | The API shall rate-limit per IP (anonymous), per user (300 requests/min) and per tenant, with a strict policy on `/auth/*`, returning 429 with `Retry-After` | Must | G: 301 calls in a minute. W: sent. T: 429 on the 301st |
| INT-005 | The API shall accept and propagate `traceparent` and return `X-Request-Id`; clients shall send `X-Client-Version` and the server may return 426 `UPGRADE_REQUIRED` | Must | G: old client. W: called. T: 426 with min version |
| INT-006 | The sync API shall provide `POST /sync/push` (batch of at most 100 ops) and `GET /sync/pull?scope=&cursor=&limit=500` using a server-assigned monotonic `sync_seq` cursor, tombstones for deletions, and a `full_resync` signal when the cursor is older than 90 days or the schema version changed | Must | G: stale cursor. W: pull. T: response `fullResync: true` |
| INT-007 | The push adapter shall use FCM HTTP v1 (`SendEachAsync`, 500 per batch), carry no marks, medical or other sensitive details, and use `data` payloads for deep links | Must | G: report card push. W: payload inspected. T: only ids and generic text |
| INT-008 | The SMS adapter `ISmsGateway` shall expose `SendAsync(templateId, vars, to)` and `ParseDlr`, support a second gateway for failover, and verify DLR webhooks by signature or IP allow-list | Must | G: primary down. W: send. T: failover gateway used |
| INT-009 | File uploads and downloads shall use pre-signed URLs with 5-minute expiry on private storage; uploads shall be limited by type (PDF, JPG, PNG, CSV, XLSX), size (5 MB, 10 MB for imports) and scanned for malware before first access | Must | G: expired URL. W: used. T: 403 from storage; app re-requests |
| INT-010 | The system shall provide XLSX and CSV import templates and PDF/XLSX exports for attendance reports, mark sheets and school data export | Must | G: template downloaded. W: filled and imported. T: dry-run passes |
| INT-011 | The Windows client shall receive in-app refresh via polling or server-sent events and shall not depend on FCM | Should | G: Windows app open. W: new circular. T: inbox updates within 60 s |

## 6. Data requirements

**Conventions (DAT-001).** Every table shall have `id` (UUIDv7), `tenant_id` (on tenant-owned tables), `created_at`, `updated_at`, `created_by` and a concurrency token (`row_version`); timestamps are `timestamptz` UTC, school dates are `date` in school time zone; every index on tenant tables shall lead with `tenant_id`.

| ID | Requirement | Pri | Acceptance criteria |
|---|---|---|---|
| DAT-002 | The database shall use one schema per module (`identity`, `tenancy`, `records`, `attendance`, `academics`, `messaging`, `audit`, `platform`) with separate migration history tables and no cross-schema foreign keys except to `tenancy.school(id)` and `identity.user(id)` | Must | G: architecture test. W: CI. T: no other cross-schema FK |
| DAT-003 | The runtime DB role `school_app` shall be a non-superuser without BYPASSRLS; schema changes shall run only as `school_owner` in the deploy step | Must | G: app connection. W: `CREATE TABLE` attempted. T: permission denied |
| DAT-004 | `attendance_entry`, `audit_log` and `messaging.delivery` shall be range-partitioned by month with partitions created at least 2 months ahead; partitioned tables shall include the partition key in the primary key | Must | G: month rollover. W: job runs. T: next partitions exist; inserts never fail for missing partition |
| DAT-005 | Attendance and marks facts shall never be hard-deleted; changes shall append audit rows and, for marks, `mark_entry_version` rows | Must | G: marks corrected. W: history queried. T: all versions retained |
| DAT-006 | Admission number shall be unique per tenant; guardian mobile shall be E.164 formatted (+91 only in MVP); email shall be case-insensitive unique per user | Must | G: mobile `98765 43210`. W: saved. T: stored `+919876543210` |
| DAT-007 | Validation: student name 1-100 chars, date of birth between 2 and 25 years ago, marks 0 to max marks with 0.5 steps (configurable), message title 80 and body 500 characters, remark 200 characters | Must | G: invalid value. W: submitted. T: 422 with field error codes |
| DAT-008 | Retention defaults: OTP records 24 h; delivery logs 12 months; audit log 3 years; attendance and marks for enrolment plus 7 years; leaving-student data anonymised after the retention period; backups age out at 35 days | Must | G: retention job. W: runs monthly. T: expired data removed or anonymised per policy and logged |
| DAT-009 | Retention periods shall be configurable in a `retention_policy` table by Platform Admin without code changes | Should | G: policy updated. W: next job. T: new period applied |
| DAT-010 | A consent record (`consent_record`) shall store user, subject student, purpose, notice version, granted_at, withdrawn_at and evidence for every consent | Must | G: consent given. W: stored. T: record immutable except `withdrawn_at` |
| DAT-011 | Backups shall use point-in-time recovery with RPO of 15 minutes or less and RTO of 4 hours or less, plus a weekly logical dump to a separate account; a restore drill shall be run quarterly | Must | G: drill. W: restore to new server. T: data complete to chosen time within 4 h |

## 7. Non-functional requirements

| ID | Category | Requirement | Pri | Verification |
|---|---|---|---|---|
| NFR-001 | Capacity | The system shall be designed for 500 schools and 500,000 users with 10x headroom by adding instances, not redesign; MVP launch capacity is 20 schools and 20,000 users | Must | Load test at 20x launch profile |
| NFR-002 | Peak load | The system shall sustain 2,000 requests/second at peak and fan out 100,000 notifications in 10 minutes without delaying `critical` queue alerts beyond the 5-minute SLA | Must | k6 load test with mixed profile |
| NFR-003 | API latency | API p95 shall be 400 ms or less for reads and 800 ms or less for writes at nominal load; sync push of 100 ops p95 1.5 s or less | Must | k6, APM dashboards |
| NFR-004 | Client performance | Android cold start shall be 3 s or less and screen transitions 300 ms or less on a 2 GB RAM reference device (Redmi 9A class); APK/AAB install size 30 MB or less | Must | Device lab run per release |
| NFR-005 | Alert latency | 95% of absence alerts shall be delivered (push ack or SMS sent) within 5 minutes of server receipt; 99% within 10 minutes | Must | Synthetic alert test every 5 min; metric `alert_delivery_seconds` |
| NFR-006 | Availability | Core API availability shall be 99.5% monthly at MVP (target 99.9% after general release); maintenance outside 06:00-18:00 IST | Must | Uptime monitor, SLO report |
| NFR-007 | Durability | RPO 15 minutes or less, RTO 4 hours or less; blob soft-delete 14 days | Must | Quarterly restore drill |
| NFR-008 | Offline | Attendance and marks entry, roster, and last 60 days of attendance shall work without connectivity; the outbox shall never discard an op until acknowledged; sync success rate shall exceed 99% | Must | Chaos test (airplane toggles, clock skew) |
| NFR-009 | Data use | Typical daily mobile session shall use 2 MB or less; list payloads gzip-compressed; pull pages 500 rows or 150 KB maximum | Should | Network trace in E2E |
| NFR-010 | Security | TLS 1.2+ with HSTS everywhere; AES-256 at rest; secrets only in Key Vault or equivalent; no secrets in repositories or images; SAST, dependency and secret scanning in CI; third-party VAPT before onboarding paying schools | Must | CI gates, pen-test report |
| NFR-011 | Tenant isolation | Zero cross-tenant reads or writes; CI shall enumerate every tenant table and assert RLS enabled, forced and policy present | Must | RLS leak suite, pen-test |
| NFR-012 | Local data protection | Android and Windows local databases shall be encrypted (SQLCipher) with keys in Keystore or DPAPI; tokens in secure storage | Must | Security review, device inspection |
| NFR-013 | Privacy in logs | Logs and traces shall exclude PII; mobile numbers masked; `tenant_id` and trace id always present | Must | Log sampling test |
| NFR-014 | Observability | OpenTelemetry traces, metrics and structured logs; custom metrics `attendance_submit_latency`, `alert_delivery_seconds`, `outbox_lag`, `sms_budget_used`, `dead_deliveries`; alerts on SLO burn | Must | Dashboard and alert review |
| NFR-015 | Usability | Core teacher flow (open class, mark, submit) shall be completable by a new teacher in under 5 minutes without training; touch targets 48 dp or larger; text scaling to 1.3x | Must | Usability test with 5 teachers |
| NFR-016 | Accessibility | Screen-reader labels on all controls, contrast ratio 4.5:1 or better, WCAG 2.1 AA targets | Should | Accessibility audit |
| NFR-017 | Localization | English and Hindi at launch via ARB files; no hard-coded strings (lint-enforced); Noto Sans and Noto Sans Devanagari bundled; Indian date, number and rupee formats | Must | Golden tests in both languages |
| NFR-018 | Compatibility | Android 8.0+ (API 26+); Windows 10 and 11 64-bit; adaptive layouts from 360 dp phones to desktop windows | Must | Device and OS matrix |
| NFR-019 | Maintainability | Module boundaries enforced by architecture tests; 70%+ unit coverage on domain and application layers; API client generated from OpenAPI, never hand-edited | Must | CI coverage and arch tests |
| NFR-020 | Deployability | Zero-downtime deploys via revision swap; database migrations follow expand-contract; one-command rollback of the app | Must | Staging deploy rehearsal |
| NFR-021 | Data residency | All personal data, backups, logs and crash reports shall be stored and processed in India regions | Must | Architecture review, region audit |
| NFR-022 | Cost control | Per-school SMS budgets and rate limits shall prevent a single tenant from consuming more than its quota of shared capacity | Should | Noisy-neighbour load test |

## 8. Compliance requirements

These are product requirements, not legal advice; counsel shall review them before launch because DPDP rules are still evolving.

### 8.1 DPDP Act 2023

| ID | Requirement | Pri | Acceptance criteria |
|---|---|---|---|
| DPDP-001 | The system shall obtain verifiable parental or guardian consent before processing a child's (under 18) personal data and record it per purpose with notice version | Must | G: new guardian. W: first login. T: consent screen shown; no child data displayed until service consent recorded |
| DPDP-002 | The system shall process personal data only for the stated purposes (service delivery, school notifications, academic records) and shall not use it for other purposes | Must | G: feature review. W: data flow audit. T: no processing outside consent purposes |
| DPDP-003 | The system shall not perform tracking, behavioural monitoring or targeted advertising directed at children; parent and student builds shall contain no third-party analytics or ad SDKs and Firebase Analytics shall be disabled | Must | G: build inspected. W: dependency and network audit. T: no analytics or ad endpoints contacted |
| DPDP-004 | The system shall let guardians view, correct and request erasure of their child's data, and shall route requests to the School Admin with a tracked status and a 30-day target response | Must | G: erasure request. W: raised in app. T: ticket created, status visible, audit entry |
| DPDP-005 | The system shall provide an in-app grievance contact and data-fiduciary details | Must | G: settings screen. W: opened. T: contact shown |
| DPDP-006 | The platform shall support the school as data fiduciary and itself as processor through a data processing agreement template, and shall maintain a sub-processor register | Must | G: onboarding. W: school created. T: DPA accepted by School Admin and stored |
| DPDP-007 | The platform shall maintain a personal-data-breach runbook covering detection, assessment, notification to the Data Protection Board and affected persons, and evidence retention | Must | G: tabletop exercise. W: run before launch. T: runbook executed within target times |
| DPDP-008 | Notifications (push and SMS) shall contain the minimum data necessary: no marks, grades, medical or disciplinary details | Must | G: all templates. W: reviewed. T: no sensitive fields in any template |
| DPDP-009 | Retention and erasure rules in DAT-008 shall be applied automatically, including anonymisation of leaving students after the retention period | Must | G: retention job. W: runs. T: records anonymised and logged |
| DPDP-010 | Personal data shall be stored and processed in India (see NFR-021) | Must | G: region audit. W: reviewed. T: no data outside India |

### 8.2 TRAI DLT (SMS)

| ID | Requirement | Pri | Acceptance criteria |
|---|---|---|---|
| DLT-001 | The platform shall operate under a registered principal entity on a DLT portal (its own, or per-school entities where the gateway requires) before any production SMS is sent | Must | G: go-live checklist. W: reviewed. T: entity ID recorded in settings |
| DLT-002 | Sender IDs (headers) and content templates shall be registered and approved for each SMS type: OTP, absence alert, report card available, generic circular, reminder; each in English and Hindi where used | Must | G: template catalogue. W: reviewed. T: each template has an approved DLT ID |
| DLT-003 | The system shall send an SMS only by template ID with variable values; the gateway shall reject unmatched content and the system shall record the error code | Must | G: unregistered text. W: send attempted. T: blocked before gateway call |
| DLT-004 | OTP SMS shall use its own transactional template and sender ID, separate from promotional or service content | Must | G: OTP. W: sent. T: uses OTP header and template |
| DLT-005 | The system shall honour opt-out and consent preferences for non-essential SMS (circular fallback) and shall not send promotional content | Should | G: guardian opts out. W: circular fallback due. T: no SMS sent |
| DLT-006 | DLT registration and template renewals shall be tracked with expiry reminders for the Platform Admin | Should | G: renewal in 30 days. W: dashboard opened. T: reminder shown |

## 9. Traceability and acceptance test strategy

### 9.1 Traceability matrix

HLD work packages: WP1 DevOps, WP2 Shared kernel, WP3 Identity, WP4 Tenancy and import, WP5 Records, WP6 Attendance, WP7 Academics, WP8 Messaging, WP9 Admin dashboard and audit, WP10 Flutter shell, WP11 Flutter features, WP12 QA, WP13 Security and compliance.

| Requirement range | PRD feature | Owning WP (server / client) | Primary test levels |
|---|---|---|---|
| TEN-001 | Tenant isolation | WP2 | Unit, RLS leak suite, pen-test |
| TEN-002 to TEN-004, TEN-009, TEN-010 | School setup and settings | WP4 / WP11 | Integration, E2E |
| TEN-005 to TEN-008 | CSV import | WP4 / WP11 (Windows) | Unit (parser), integration, E2E, security (injection) |
| AUTH-001 to AUTH-012 | Login, RBAC, sessions | WP3 / WP10, WP11 | Unit, integration, contract, abuse tests |
| ATT-001 to ATT-010 | Attendance and offline sync | WP6 / WP10 (sync engine), WP11 | Unit, integration, sync chaos, E2E, device matrix |
| ATT-011 to ATT-014, ATT-018 | Absence alerts | WP6 + WP8 / WP11 | Integration, latency synthetic, load |
| ATT-015 to ATT-017 | Reports | WP6 / WP11 | Integration, performance |
| STU-001 to STU-008, STU-011 | Student records | WP5 / WP11 | Unit, integration, contract |
| STU-009, STU-010, DPDP-001 | Consent | WP5, WP13 / WP11 | Integration, E2E, legal review |
| ACA-001 to ACA-006 | Exams and marks workflow | WP7 / WP11 | Unit (grading golden), integration, sync conflict |
| ACA-007 to ACA-012 | Report cards | WP7 + WP8 / WP11 | Golden PDF (English, Hindi), load, E2E |
| COM-001 to COM-014 | Reminders and circulars | WP8 / WP11 | Unit, integration (outbox, fallback), load, DLR webhook tests |
| ADM-001 to ADM-007 | Dashboard and audit | WP9 / WP11 | Integration, performance |
| PLT-001 to PLT-006 | Platform console | WP4, WP9 / WP11 | Integration, security review |
| INT-001 to INT-011 | API and adapters | WP2, WP3, WP8 / WP10 | Contract tests, oasdiff gate |
| DAT-001 to DAT-011 | Data and backup | WP2, WP1 | Migration tests, restore drill |
| NFR-001 to NFR-022 | Quality attributes | WP1, WP2, WP12 | Load, device, chaos, accessibility, security |
| DPDP-001 to DPDP-010, DLT-001 to DLT-006 | Compliance | WP13, WP8 | Review, audit, E2E |

Every requirement ID shall appear in at least one automated test name or manual test case; a CI check shall list IDs without tests.

### 9.2 Acceptance test strategy

| Level | Scope | Tooling | Gate |
|---|---|---|---|
| Unit | Domain rules, grading, state machines, validators, sync engine (fake clock and server) | xUnit, FluentAssertions; Flutter test | 70%+ coverage on domain and application; runs on every PR |
| Architecture | Module boundaries, no controller to DbContext, `ISystemScope` whitelist | NetArchTest or ArchUnitNET | Zero violations |
| Integration | Handlers and repositories against real PostgreSQL using the real migrations and the `school_app` role | Testcontainers | Pass on every PR |
| RLS leak suite | Enumerate all tables; per-table SELECT, INSERT, UPDATE, DELETE under tenant A against tenant B rows; no tenant set returns zero rows; API-level IDOR returns 404 | Testcontainers, generated tests | Zero leaks; blocks merge |
| Contract | Server against OpenAPI; Flutter client against a mock server generated from the spec | Schemathesis or Dredd, Prism | Pass; oasdiff blocks breaking changes |
| Component | Outbox, fan-out, fallback timing, retries, SMS budget with fake FCM and gateway | Testcontainers, fakes | Timings within SLA on fake clock |
| E2E | Role journeys: import then attendance then alert; marks workflow then report card then parent notification; circular scheduled then delivered | Flutter integration_test against staging | Nightly green |
| Sync chaos | Airplane toggles, duplicate batches, clock skew, killed app mid-sync | Scripted device tests | Zero lost or duplicated ops |
| Performance and load | Peak profile 2,000 req/s, 100,000 notifications in 10 min, 60-student report batch, 5,000-student search | k6 | NFR-002, NFR-003 targets met |
| Security | SAST (CodeQL), dependency and secret scans each PR; DAST on staging; OTP brute force, SMS pumping, JWT and refresh reuse, mass assignment, CSV injection, SAS guessing | CodeQL, OWASP ZAP, manual | No high or critical findings open |
| Device and OS matrix | Android 8, 10, 13, 14 on 2 GB and 4 GB devices; Windows 10 and 11; English and Hindi; 1.0x and 1.3x text | Device lab, golden tests | No blocker defects; cold start 3 s or less |
| Accessibility | Screen reader, contrast, touch targets | TalkBack, Accessibility Insights | AA targets met on core flows |
| UAT (pilot) | Two to three schools run real attendance and one exam cycle | Pilot checklist | Exit criteria below |

### 9.3 Entry and exit criteria

**Entry to system test:** all Must requirements for the module implemented; OpenAPI fragment merged; migrations applied cleanly on a fresh and an upgraded database; unit and integration suites green.

**Exit from system test (pilot readiness):**

- 100% of Must requirements have passing automated tests; Should requirements 80% or more.
- RLS leak suite and architecture tests green on the release candidate.
- NFR-002, NFR-003 and NFR-005 met in the load and synthetic tests.
- No open critical or high defects; no more than 10 open medium defects with workarounds.
- Restore drill completed once; DLT templates approved; DPDP consent flow and breach runbook reviewed by counsel.
- Pen-test of tenant isolation and authentication completed with findings closed.

**Exit from pilot (general release):** at least 90% of class sessions submitted by teachers on school days for 4 weeks; 95% of absence alerts within 5 minutes; crash-free sessions 99.5% or higher on Android; no cross-tenant incident; School Admin sign-off per pilot school.

---

## 10. Post-MVP & Adoption Roadmap Requirements (Benchmarked vs. K-12 Portals)

The following requirements govern Phase 2/3 and daily-habit adoption features benchmarked against leading Indian & global K-12 portals (Edunext, MyClassboard, Teachmint, Fedena, Entab CampusCare, ClassDojo). Status badges track actual implementation in this repository: **`Implemented`** (backend + API + UI/tests complete), **`Partial`** (backend or partial UI only), **`Planned`** (not yet built).

### 10.0 MVP Core Implementation Status Summary

| Module Prefix | Range | Current Status | Notes |
|---|---|---|---|
| `TEN` | `TEN-001`..`TEN-008`, `TEN-010` | **Implemented** | Multi-tenant RLS (`school_app` + `TenantTransactionInterceptor`), onboarding, CSV dry-run/commit, settings, plan limits. (`TEN-009` Promotion is `Planned` under `PRO-001..003`). |
| `AUTH` | `AUTH-001`..`AUTH-008`, `AUTH-010` | **Implemented** | OTP + HMAC-SHA256 + rate limit, Argon2id staff login + lockout, JWT + rotating refresh tokens, school switch, device sessions. (`AUTH-009`, `AUTH-011`, `AUTH-012` are `Partial`/`Planned`). |
| `ATT` | `ATT-001`..`ATT-002`, `ATT-004`..`ATT-016` | **Implemented** | Sessions, 2-tap UI, Drift offline queue, `/sync/push` & `/sync/pull`, cut-off & edit requests, audit, `AbsenceRecorded` outbox + SMS fallback, reports. (`ATT-003` benchmark, `ATT-017` staff leave, `ATT-018` nightly job are `Partial`/`Planned`). |
| `STU` | `STU-001`..`STU-007`, `STU-009`..`STU-010` | **Implemented** | Students, guardians, AES-256-GCM sensitive fields + read audit, search, soft-delete, DPDP consent & withdrawal. (`STU-008` history is `Partial`; `STU-011` binary storage is `Partial`). |
| `ACA` | `ACA-001`..`ACA-011` | **Implemented** | Exams, subjects, grade scales, bulk marks + concurrency, workflow transitions + reopen, QuestPDF English/Devanagari report cards, publish notify, read receipt, results. (`ACA-012` `FLAG_SECURE` is `Planned`). |
| `COM` | `COM-001`..`COM-014` | **Implemented** | Teacher/Admin composer, scheduling/outbox queues, audience dedupe, FCM/SMS fallback + DLT cap ledger, retry + dead state, DLR webhook, inbox/ack/lang. |
| `ADM` | `ADM-001`..`ADM-006` | **Implemented** | Admin dashboard, teacher assignments, substitute grants (`API`), immutable audit log & search, CSV exports. (`ADM-007` 3-yr archive cron is `Planned`). |
| `PLT` | `PLT-001`..`PLT-003`, `PLT-006` | **Implemented** | Platform overview/school limits, `TENANT_SUSPENDED` block, SMS cap, whitelisted `ISystemScope`. (`PLT-004` impersonation, `PLT-005` feature flags are `Planned`). |

### 10.1 Digital Homework & Daily Class Diary (`HW`)

| ID | Requirement statement | Priority | Status | Acceptance criterion (G / W / T) |
|---|---|---|---|---|
| HW-001 | The system shall allow assigned subject teachers to publish a daily homework assignment specifying subject, title, instructions, due date, and optional attachment (PDF/image up to 5 MB) | Should | Implemented | G: Class 10A Math teacher. W: submits homework for tomorrow. T: homework stored with tenant and class isolation; client syncs within 60 s |
| HW-002 | The system shall cache homework assignments offline in local encrypted SQLite and display today's and pending homework to students and parents | Should | Partial (Diary UI + `SharedPreferences` offline cache built; Drift SQLite table pending) | G: parent opens app offline. W: views homework. T: cached entries for active academic week rendered with due dates |
| HW-003 | The system shall emit a `HomeworkPublished` event on submission and dispatch a batched daily diary push notification to linked parents at 15:30 IST | Should | Implemented | G: teachers post homework. W: 15:30 IST `DailyScheduledJobsWorker` runs. T: `DailyHomeworkDiaryDigestEvent` & `HomeworkPublishedEvent` queued in outbox |
| HW-004 | The system shall let teachers toggle a binary completion flag (`Done` / `Incomplete`) per student during class without affecting scholastic grades | Could | Implemented | G: teacher opens homework tracker. W: marks 5 incomplete. T: completion status logged; visible to parent in diary |

### 10.2 Parent Prior Leave Request Workflow (`LV`)

| ID | Requirement statement | Priority | Status | Acceptance criterion (G / W / T) |
|---|---|---|---|---|
| LV-001 | The system shall let parents submit a student leave request specifying start date, end date, reason category (`Medical`, `Family Event`, `Other`), text note, and optional medical certificate | Should | Implemented | G: parent of student. W: submits 2-day leave request. T: request stored in `attendance.leave_requests` with `Pending` status; notification sent to class teacher |
| LV-002 | The system shall let the class teacher or School Admin approve or reject the leave request with an optional remark | Should | Implemented | G: class teacher. W: approves leave request. T: status updated to `Approved`; parent notified; audit row appended |
| LV-003 | The system shall automatically pre-populate the student's morning attendance as `Approved Leave` on approved dates, and shall suppress the automated `AbsenceRecorded` push and DLT-SMS alerts | Should | Implemented | G: approved leave for today. W: morning roll call submitted with student absent. T: attendance marked `Excused` ("Approved Leave"); zero absence alerts dispatched to parent |

### 10.3 Classroom Timetable & One-Tap Substitute Coverage (`TTB`)

| ID | Requirement statement | Priority | Status | Acceptance criterion (G / W / T) |
|---|---|---|---|---|
| TTB-001 | The system shall let the School Admin configure weekly class schedules (periods 1 to 8, subject, room, teacher) with automatic double-booking conflict detection | Should | Planned | G: teacher already assigned to 9B Period 3. W: admin assigns same teacher to 10A Period 3. T: 409 `TEACHER_SCHEDULE_CONFLICT` |
| TTB-002 | The system shall let the School Admin assign a substitute teacher for absent staff for specific dates and periods; the substitute shall automatically receive scoped roster and marks access | Should | Partial (`Dashboard` `SubstituteGrant` API exists; UI & period-level timetable pending) | G: teacher on sick leave. W: admin grants substitute cover to Teacher B. T: Teacher B sees class in roster; actions audited as substitute |
| TTB-003 | The system shall display today's and tomorrow's bell schedule to students and parents with subject book packing recommendations | Could | Planned | G: student opens timetable. W: views tomorrow. T: periods and required textbooks displayed |

### 10.4 Annual Student Promotion, Certificates & Compliance (`PRO`, `STU`)

| ID | Requirement statement | Priority | Status | Acceptance criterion (G / W / T) |
|---|---|---|---|---|
| PRO-001 | The system shall provide an automated year-end rollover wizard to promote students from Class $N$ to Class $N+1$ into a new Academic Year | Should | Planned | G: active year 2026-2027. W: rollover executed. T: students enrolled in 2027-2028; past academic records preserved immutable |
| PRO-002 | The system shall preserve historical enrollment links so that promoted students and parents retain lifetime read-only access to past years' QuestPDF report cards and attendance logs | Should | Planned | G: student promoted to Class 11. W: opens Grade 10 history. T: past report card PDF retrieved seamlessly |
| PRO-003 | The system shall archive graduating Class 12 students into `records.alumni` upon graduation while terminating active daily attendance requirements | Should | Planned | G: Class 12 batch finishes. W: admin marks graduated. T: active memberships end; records retained for TC generation |
| PRO-004 | The system shall generate serial-numbered Transfer Certificates (TC), Bonafide Certificates, and Character Certificates via QuestPDF with school branding and audit log | Should | Planned | G: student leaves school. W: Admin issues TC. T: QuestPDF generated with unique serial no., archived in storage, audit row appended |
| STU-012 | The system shall store and validate optional UDISE+ Permanent Education Number (PEN) and 12-digit APAAR ID per student and export UDISE+-aligned CSV files | Should | Planned | G: valid 12-digit APAAR ID entered. W: UDISE export run. T: formatted report downloadable by School Admin |
| STU-013 | The system shall let teachers record positive behavioral/co-curricular remarks and recognition badges visible to parents without exposing notes to other students | Could | Planned | G: teacher awards "Leadership" badge. W: saved. T: parent sees badge in child feed; other parents see nothing |
| ACA-013 | The system shall support NEP 2020 holistic / co-scholastic descriptive grading (Art, Sports, Discipline, Life Skills) on term mark sheets and QuestPDF report cards | Should | Planned | G: co-scholastic rubric configured. W: grades saved & published. T: rendered cleanly in report card PDF |

### 10.5 Online UPI Fee Collection, Monthly Roster & Automated Reconciliation (`FEE`)

| ID | Requirement statement | Priority | Status | Acceptance criterion (G / W / T) |
|---|---|---|---|---|
| FEE-001 | The system shall allow the School Admin to define monthly fee structures per grade level (Tuition, Transport, Lab, Activity) with custom monthly due dates (April to March) | Could | Implemented | G: admin configures Monthly fee (e.g., April 2026). W: saved & published to section. T: fee structure and itemized student monthly invoices persisted in `fees` schema with RLS |
| FEE-002 | The system shall allow parents to view outstanding fee dues and initiate payment via Indian UPI intent (GPay, PhonePe, Paytm, BHIM) or Netbanking | Could | Implemented | G: parent in portal. W: clicks Pay via UPI. T: NPCI `upi://pay?...` payment intent generated with unique merchant reference (`VIDY...`); counter Cash/Cheque also supported |
| FEE-003 | The system shall verify the payment gateway webhook signature, reconcile the transaction in the tenant ledger, and generate a tamper-proof QuestPDF receipt with QR verification | Could | Implemented | G: signed payment callback (`X-Fee-Signature` HMAC-SHA256). W: webhook verified. T: ledger reconciled to `Paid` and bilingual QuestPDF receipt issued with SHA-256 verification hash |
| FEE-004 | The system shall dispatch automated gentle dues reminders via push notification 3 days prior to the monthly deadline, subject to school settings | Could | Implemented | G: unpaid ledger 3 days before due date. W: `DailyScheduledJobsWorker` (09:00 IST) or `/api/v1/fees/reminders/dispatch` runs. T: `FeeDueReminderEvent` queued in outbox |
| FEE-005 | The system shall provide a Class- and Section-wise fee roster grid filterable by Class, Section, Month (April to March), Status (Paid, Partial, Overdue), and student search (Name, Roll, Admission No), accessible to both SchoolAdmin and Class Teachers (`FeesRead`) | Should | Planned | G: fee clerk or class teacher selects Class 10-A and Month April 2026. W: query evaluated. T: displays all students with Billed, Concession, Paid, Balance, Status, and action buttons |
| FEE-006 | The system shall allow Fee Counter Operators to record offline counter payments (Cash, Cheque, DD, POS swipe) with manual late fee / waiver entry and issue consecutive bilingual printed receipts | Should | Implemented | G: parent pays cash at counter with ₹100 manual late fine or waiver. W: clerk records offline payment. T: invoice updated, payment logged, and bilingual QuestPDF receipt downloadable |
| FEE-007 | The system shall provide an Executive Fee Dashboard aggregating collection rate, total outstanding arrears, and defaulter counts broken down class-wise for Management, Principal & Teachers | Should | Planned | G: Principal or Teacher opens Fee Analytics. W: dashboard renders. T: shows class-by-class collection percentages and aging arrears (>30d, >60d, >90d) |
| FEE-008 | The system shall allow assigning fee concessions (RTE Act 25%, sibling discount, staff child, merit scholarship) with approval tracking | Could | Planned | G: RTE student admission. W: clerk applies 100% tuition concession. T: invoice generated with concession deducted and reason logged in audit |

### 10.6 AI Early Academic Diagnostic Warnings (`AI`)

| ID | Requirement statement | Priority | Status | Acceptance criterion (G / W / T) |
|---|---|---|---|---|
| AI-001 | The system shall analyze formative unit test scores across terms and flag students whose subject percentage declines by $\ge 15\%$ across two consecutive evaluations | Could | Planned | G: student drops from 82% to 64%. W: exam approval committed. T: student flagged in Teacher Academic Risk feed |
| AI-002 | The system shall compute an integrated risk score combining academic drop with attendance $< 75\%$ to generate an executive counseling advisory for the Principal | Could | Planned | G: student with 72% attendance and failing marks. W: weekly analytics job runs. T: executive risk card generated in Admin Dashboard |
| AI-003 | The system shall generate pre-formatted Parent Counseling Notes highlighting specific subject learning gaps for Parent-Teacher Meetings (PTM) | Could | Planned | G: teacher opens PTM preparation. W: selects student. T: summary of marks decline and attendance pattern exported |

### 10.7 Safety, Calendar, Two-Way Engagement & Admissions (`SEC-GATE`, `CAL`, `PTM`, `CRM`, `SUP`, `TRN`)

| ID | Requirement statement | Priority | Status | Acceptance criterion (G / W / T) |
|---|---|---|---|---|
| SEC-GATE-001 | The system shall render a digital Student ID card in the Parent App with a time-based rotating QR code pass for authorized gate pickup verification | Could | Planned | G: afternoon school dispersal. W: gate guard scans QR with staff app. T: student photo, parent details, and pickup authorization confirmed in $< 1$ s |
| CAL-001 | The system shall manage an academic holiday & event calendar per tenant, automatically suppressing pending-attendance alerts and roll calls on declared holidays | Should | Planned | G: holiday declared for today. W: 11:00 cut-off check runs. T: section not flagged as missing attendance |
| COM-015 | The system shall provide moderated, working-hour-gated two-way messaging between parents and assigned teachers without exposing personal phone numbers, fully audited | Could | Planned | G: parent sends message at 21:00 (after hours). W: submitted. T: queued cleanly for teacher's next working window; zero phone number exposure |
| PTM-001 | The system shall let teachers publish Parent-Teacher Meeting (PTM) time slots and let guardians book or reschedule one slot per child | Could | Planned | G: 10 slots published. W: parent books 10:15 AM. T: slot locked atomically (`409` on race); reminder queued |
| CRM-001 | The system shall track prospective admission enquiries (child details, parent contact, source, interaction stage) and support 1-click conversion to an enrolled `Student` record | Could | Planned | G: enquiry marked Admitted. W: Convert clicked. T: student & guardian created with admission no. and carried-over consent |
| SUP-001 | The system shall provide a tracked Parent/Staff Helpdesk for fee, transport, or certificate queries routed to School Admin with SLA status | Could | Planned | G: parent submits bonafide certificate request. W: ticket created. T: School Admin resolves and parent sees updated status |
| TRN-001 | The system shall store bus routes, stops, vehicle/attendant metadata, and send guardian push alerts on student boarding and de-boarding | Could | Planned | G: bus attendant taps Boarded at Stop 3. W: synced. T: guardian receives push notification with timestamp |
| TRN-002 | The system shall optionally display live bus GPS coordinates to parents of assigned students during active route trips | Could | Planned | G: trip active. W: parent opens Transport tab. T: live pin updates every 15 s for assigned route only |

### 10.8 Official WhatsApp Business Channel Integration (`WA`)

| ID | Requirement statement | Priority | Status | Acceptance criterion (G / W / T) |
|---|---|---|---|---|
| WA-001 | The system shall integrate with the Meta WhatsApp Cloud API to deliver verified green-badge critical emergency alerts and report card download links to opted-in parents | Could | Planned | G: school emergency closure. W: admin broadcasts emergency notice. T: WhatsApp template message dispatched to parents |
| WA-002 | The system shall ensure zero promotional marketing content and strictly adhere to WhatsApp Utility and Authentication conversation categories | Could | Planned | G: message queued. W: category checked. T: non-utility content blocked; DLT and WhatsApp template compliance enforced |
