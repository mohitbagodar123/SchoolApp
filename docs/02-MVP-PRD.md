# School Management App: MVP PRD

2026-10-28 · Mohit Kumar

## 1. Product summary

The MVP gives Indian K-12 schools a single digital system for the daily loop: who came, how students are doing, and telling parents quickly. It ships as one Flutter app (Android for teachers, parents and students; Windows for admin staff) on an ASP.NET Core multi-tenant backend, so many schools run on one platform from day one.

**Problem.** Attendance lives on paper, marks in Excel, and parent communication in WhatsApp groups. Parents learn about absences and weak results late; teachers lose hours to clerical work; principals have no live view.

**Vision.** Every attendance mark, result and school notice reaches the right parent within minutes, with the school in full control of its own data.

**MVP goals**

- Teacher marks a class's attendance in under 2 minutes, even offline.
- 95% of absence alerts reach the parent within 5 minutes of submission (push first, SMS fallback).
- A new school goes from signup to first attendance in under 1 working day using CSV import.
- Report cards are published to parents as PDFs with a read receipt.
- Teachers and admins send reminders and circulars to targeted audiences with delivery and read tracking.
- Zero cross-school data exposure, verified by automated tests on every build.

**Release criteria (ready for pilot)**

- All Must requirements in the MVP SRD pass acceptance tests.
- Row-level-security leak suite and contract tests are green in CI.
- Load test at the peak profile (8:00-9:30 IST) meets the targets in the SRD.
- DLT registration, SMS templates and parental consent notice (English and Hindi) approved.
- Backup restore drill completed once; independent security review of auth and tenancy done.
- Pilot school trained and its data imported.

## 2. Personas and key journeys

| Persona | Device | Primary jobs in the MVP | Key journey |
| --- | --- | --- | --- |
| School Admin (principal, office staff) | Windows desktop; Android as backup | Set up the school, import students and staff, assign teachers to classes, publish results, send circulars, watch the daily dashboard, handle attendance corrections | Day-1 setup: create academic year, classes and sections, upload CSV, fix import errors, assign teachers, invite staff |
| Teacher | Android phone or tablet | Mark attendance, enter marks, see class roster and history, send reminders | 7:55 am: open app, pick class, mark absentees, submit; parents of absent students are alerted. Later: enter marks, submit for approval |
| Parent / guardian | Android phone, often low-end, often shared | See child's attendance, results, notices; get alerts; request leave later | Receives absence alert, opens app, sees attendance history; later receives report card and opens it |
| Student (grade 6+) | Android phone or tablet | View own attendance, results, announcements | Checks announcements and own published results |
| Platform Super-Admin (our team) | Browser or Windows admin console | Onboard schools, set limits and SMS budgets, monitor health, support | Creates a school, sets plan limits, invites the first Admin |

**Role rules.** One person can hold several roles (a teacher who is also a parent). A parent can link several children, including across schools. Students under 13 have read-only access and no messaging. A teacher sees only the classes and subjects assigned to them.

## 3. MVP scope

| Module | In MVP | Deferred / Post-MVP Roadmap |
| --- | --- | --- |
| Tenancy and onboarding | School creation & initial Principal provisioning (with temporary password handoff) by `SuperAdmin`, academic year, classes, sections, subjects, settings, CSV import with dry-run (`Implemented`) | Self-serve signup, plans and billing, SSO, white-label (`Planned`) |
| Identity and access | Mobile OTP login (parents, students), email and password (staff), forced first-login password rotation, restrictive `SuperAdmin` Master PIN MFA + optional IP/VPN allowlist, device sessions, school switching (`Implemented`) | TOTP 2FA, custom roles, biometric/PIN app unlock (`Planned`) |
| Attendance | Daily and period-wise marking, offline, cut-off, audited corrections, parent absence alerts, reports and export (`Implemented`) | Parent prior leave requests (`LV-001..003`, `Implemented`), QR or biometric check-in, staff attendance (`ATT-017`) |
| Student records | Profiles, guardians and linking, enrolment history, sensitive-data protection, documents list, consent records, year-end promotion (`PRO-001`), TC/Bonafide QuestPDFs (`PRO-004`), UDISE+/APAAR ID export (`STU-012`) (`Implemented`) | Behavior/achievement badges (`STU-013`) |
| Academics | Exams, subjects, grading scales, marks entry and approval workflow, report card PDF, parent notification (`Implemented`), custom exam schedule setup + Hall Tickets & Student ID Cards (`Implemented`) | Co-scholastic NEP holistic grades (`ACA-013`), AI early risk flags (`AI-001`) |
| Communication | Teacher reminders, admin circulars, scheduling, audience targeting, push with SMS fallback, delivery and read tracking (`Implemented`) | WhatsApp Business gateway (`WA-001`), two-way moderated chat (`COM-015`), PTM slot booking (`PTM-001`) |
| Daily Operations | Classroom morning roll call, cut-off governance, DLT absentee fallback, Digital Homework & Class Diary with attachment upload & section alerts (`Implemented`), Class Timetable & Proxy Substitutions (`TTB-001..003`, `Implemented`), School Holiday Calendar & Events (`CAL-001`, `Implemented`) | Parent helpdesk tickets (`SUP-001`) |
| Admin & Commercial | Dashboard, audit log, data export, CSV onboarding engine, Monthly class-wise student fee roster, fee structure editor, cash counter sessions, late fees, student credit ledger, UPI fee collection & QuestPDF receipts (`FEE-001..008`, `Implemented` with Parent-scoped access) | Admissions CRM (`CRM-001`), digital gate pass (`SEC-GATE-001`), bus GPS tracking (`TRN-001`) |
| Parent Smart Tracking | Multi-child switcher, Subject Performance & Trend Analytics, Monthly Attendance Calendar, Child Timetable + Proxy View, Homework Progress & Due Tracker, Admit & ID Card Download (`Implemented`) | Teacher-parent behavior badges (`STU-013`), live transport GPS (`TRN-001`) |
| Platform | Super-admin console for tenants, limits, SMS budgets, health (`Implemented`) | Billing automation, usage analytics warehouse (`Planned`) |

**Post-MVP & Adoption Roadmap (Documented in SRD Section 10 — Benchmarked vs. Indian & Global K-12 Portals):**
1. **Tier 1 — Daily Habit & Classroom Loops**: Digital Homework & Class Diary (`HW-001` to `HW-004`), Parent Prior Leave Requests (`LV-001` to `LV-003`), Class Timetable & Substitute View (`TTB-001` to `TTB-003`), and School Holiday Calendar (`CAL-001`).
2. **Tier 2 — Indian K-12 Compliance & Certificates**: Transfer Certificate / Bonafide QuestPDF Generator (`PRO-004`), Annual Promotion Engine (`PRO-001` to `PRO-003`), UDISE+ PEN & APAAR ID Export (`STU-012`), Co-Scholastic & Behavior Notes (`ACA-013` / `STU-013`), and WhatsApp Business Cloud API (`WA-001` to `WA-002`).
3. **Tier 3 — Commercial, Engagement & Safety Multipliers**: Online UPI Fee Collection & Receipts (`FEE-001` to `FEE-004`), Two-Way Moderated Chat & PTM Slot Booking (`COM-015`, `PTM-001`), Admissions Enquiry CRM (`CRM-001` to `CRM-002`), Parent Helpdesk (`SUP-001`), AI Early Academic Risk Flags (`AI-001` to `AI-003`), Digital Student ID Gate Pass (`SEC-GATE-001`), and Bus Transport Tracking (`TRN-001` to `TRN-002`).

**Hard constraints:** India-region data residency; children's data handled under the DPDP Act 2023; SMS only through DLT-registered templates; Android 8.0+ and Windows 10/11; English and Hindi at launch.

## 4. Feature specifications

Each story has acceptance criteria (AC). Numbered requirements that make these testable are in the MVP SRD.

### 4.1 School onboarding and import

| Story | Acceptance criteria |
| --- | --- |
| As a Super-Admin, I log in restrictively and create a school with name, board, timezone, languages, SMS budget, and initial Principal credentials | Super-Admin passes Email + Password + Platform Master PIN MFA (and optional IP allowlist); school appears in `/platform/schools`; one-time temporary password is shown for Principal handoff; Principal is forced to change password on first login; school data is invisible to other schools (`Implemented`) |
| As an Admin, I set up the academic year, terms, classes, sections and subjects | Year starts in April by default and is editable; one current year; sections unique per class; changes after attendance exists are blocked or warned |
| As an Admin, I upload CSV or Excel files for students, guardians and staff | Downloadable templates; a dry-run reports row-level errors (missing fields, duplicate admission numbers, bad mobile numbers) without saving; commit imports only valid rows or all-or-nothing per my choice; up to 5,000 rows per file; formula-injection characters are neutralised; a summary report can be downloaded |
| As an Admin, I assign teachers to class-section-subject and name class teachers | A teacher sees only assigned classes; one class teacher per section |

### 4.2 Login and access

| Story | Acceptance criteria |
| --- | --- |
| As a parent or student, I log in with my mobile number and a 6-digit OTP | OTP valid 5 minutes, 5 attempts; 60-second resend wait; limits per number and per IP; unknown numbers get the same generic response; the OTP message uses a DLT-approved template |
| As staff, I log in with email and password | Password rules enforced; lockout after repeated failures; reset by emailed one-time link |
| As a user with more than one school, I switch school | A new token is issued for the chosen school; data from the previous school is cleared from the screen |
| As a user, I see and revoke my signed-in devices | Revoked device is logged out within one refresh cycle (15 minutes at most) |

### 4.3 Attendance

| Story | Acceptance criteria |
| --- | --- |
| As a teacher, I mark attendance (present, absent, late, leave) for my section, daily or per period as the school configures | All students default to present; two taps change a status; list of 60 students submits in under 2 minutes of work; student photo thumbnails optional |
| As a teacher with no signal, I still mark and submit | Saved locally with a visible "not synced" badge; syncs automatically when online; duplicate submissions never create duplicate records |
| As a parent, I get an alert when my child is marked absent | Push within 5 minutes of the sync; if not delivered 3 minutes after the push, an SMS is sent; no alert for approved leave; one alert per child per day or period; correction sends a correction notice |
| As a teacher, I correct a mistake before the cut-off | Default cut-off 11:00 for daily attendance (school-configurable); every change is audited with who, when, old and new value |
| As an Admin, I correct attendance after the cut-off | Reason is mandatory; change is visible in audit and in the parent's history |
| As an Admin or teacher, I see attendance reports | Per student, per class, by month; defaulters list below a threshold (default 75%); export to Excel and PDF |
| As a parent, I view my child's attendance | Calendar view with monthly percentage; last 60 days available offline |

### 4.4 Student records

| Story | Acceptance criteria |
| --- | --- |
| As an Admin, I create and edit student profiles | Admission number unique per school; fields: name, date of birth, gender, class and section, guardians, address, photo; soft-delete only |
| As an Admin, I link guardians to students | One guardian can link several students; one primary contact per student; the guardian's mobile number becomes their login after verification |
| As an Admin, I record sensitive data (medical notes, ID references) | Visible only to Admin and the class teacher; stored encrypted; full government ID numbers are not stored; every read is audited |
| As a parent, I give consent for my child's data processing at first login | A versioned notice in English and Hindi; consent is recorded per purpose with a timestamp; withdrawal is possible in the app |
| As an Admin, I promote, move, or transfer out a student | History is preserved; transferred-out students stop appearing in rosters and alerts |

### 4.5 Exams, marks and report cards

| Story | Acceptance criteria |
| --- | --- |
| As an Admin, I define exams, subjects per class, maximum marks and a grading scale | Scale maps percentage to grade; changes blocked once marks are published |
| As a teacher, I enter marks for my subject and section | Grid entry works offline; values validated against maximum marks; absent and exempt flags; draft status until I submit |
| As a class teacher or Admin, I approve submitted marks | Workflow is draft, submitted, approved, published; approver is recorded; rejected marks return to the teacher with a comment |
| As an Admin, I publish results | Published marks are locked; later corrections need Admin reopening and create a new version; parents are notified |
| As a parent, I receive the report card | PDF with school branding, subject marks, grades, attendance summary and remarks; generated in under 10 seconds; push notice without marks in the text; read receipt recorded; Hindi names render correctly |
| As a student or parent, I see subject-wise results per exam | Latest published results first; comparison with class average is out of the MVP |

### 4.6 Reminders, announcements and circulars

| Story | Acceptance criteria |
| --- | --- |
| As a teacher, I send a reminder to my section, class or selected parents | Choose audience, message (up to 500 characters), optional attachment; teachers can reach only their own sections |
| As a teacher or Admin, I schedule a message, including recurring ones | Date and time in the school's timezone; weekly recurrence; cancel before send |
| As an Admin, I send a circular to the whole school, a class, or a role | Optional PDF or image attachment; priority flag for urgent notices |
| As a sender, I see delivery and read status | Counts for sent, delivered, read, failed; list of unread parents; resend to unread |
| As the school, I control SMS spend | Monthly SMS cap per school; admin warned at 80%; OTP and urgent alerts have reserved allowance; SMS carries only pre-approved template text |
| As a parent, I read notices in an inbox | Unread badge; messages kept for the academic year; notification opens the right screen |

### 4.7 Admin dashboard and audit

| Story | Acceptance criteria |
| --- | --- |
| As an Admin, I see a daily dashboard | Attendance submitted versus pending sections; absentee count; unpublished marks; failed or dead deliveries; refreshes at most every minute |
| As an Admin, I search the audit log | Filter by user, action, student and date; includes attendance changes, marks changes, sensitive-data reads, exports and role changes; cannot be edited |
| As an Admin, I export school data | CSV exports for students, attendance and marks; each export is audited |

### 4.8 Platform console

| Story | Acceptance criteria |
| --- | --- |
| As a Super-Admin, I list and manage schools | Create, suspend, resume; set student cap, SMS budget and feature flags |
| As a Super-Admin, I see platform health | Active schools, delivery success rate, alert latency, failed jobs; I cannot read school student data without a time-boxed, audited access grant |

## 5. Business rules

| Rule | Default | Configurable by |
| --- | --- | --- |
| Attendance mode | Daily by class teacher | School Admin (daily or per period) |
| Attendance edit cut-off for teachers | 11:00 school time | School Admin |
| Edits after cut-off | Admin only, reason required | Fixed |
| Statuses | Present, Absent, Late, Leave | Fixed in MVP |
| Defaulter threshold | 75% attendance | School Admin |
| Absence alert | Push at once; SMS if not delivered after 3 minutes; none for approved leave | SMS fallback on or off per school |
| Marks workflow | Draft, submitted, approved, published | Approval by class teacher can be switched to Admin-only |
| Published marks | Locked; reopen by Admin only, new version kept | Fixed |
| Grading scale | Percentage bands to grade | School Admin |
| Notification content | No marks, medical details or full names of other students in push or SMS text | Fixed |
| SMS budget | Monthly cap per school; 80% warning; reserved allowance for OTP and urgent alerts | Super-Admin |
| Message retention | Academic year plus 1 year | Super-Admin |
| Audit retention | 3 years (to be confirmed with legal counsel) | Super-Admin |
| Student under 13 | Read-only access, no messaging | Fixed |
| Consent | Required from a guardian before any child's data is shown in the parent app | Fixed |
| Cross-school access | Never; a missing record and a record in another school look identical (not found) | Fixed |
| Parent number change | Needs OTP on the old number or Admin approval | Fixed |

## 6. Key screens and UX principles

**Principles.** Fewest taps for daily work (attendance in 2 taps per exception). Works on a 2 GB RAM phone and a weak network. Always shows sync state. Large touch targets, readable at 1.3x text scale, English and Hindi switch at any time. Notifications never reveal marks or medical details. Desktop screens are dense and keyboard friendly.

| Role | Screens (MVP) |
| --- | --- |
| Teacher (Android) | Home with today's sections and pending attendance; attendance marking; roster and student card; marks entry grid; message composer and sent list; profile and devices |
| Parent (Android) | Child switcher; child summary; attendance calendar; results list and report card viewer; notice inbox; consent and notification settings; profile and devices |
| Student (Android) | Today's notices; own attendance; own results |
| Admin (Windows) | Dashboard; students, guardians and staff tables with search; CSV import wizard with error report; classes, sections, subjects and assignments; attendance reports and corrections; exams and marks approval and publish; circulars with scheduling and delivery stats; audit log; settings (cut-off, SMS cap, grading scale, branding) |
| Super-Admin | School list and detail; limits and SMS budget; platform health |

**Shared states.** Offline banner, unsynced badge, empty states with the next action, and error messages keyed to a stable error code so wording can be translated.

## 7. Success metrics and analytics events

Analytics are operational and privacy-safe: no advertising or behavioural profiling of children, and no third-party analytics SDKs in the parent and student apps.

| Metric | Target | Source |
| --- | --- | --- |
| Sections with attendance submitted by cut-off | 90% | Attendance sessions |
| Absence alerts delivered within 5 minutes | 95% | Delivery records |
| Parents active weekly | 60% of linked guardians | Sessions |
| Report cards opened within 7 days of publish | 70% | Read receipts |
| Time from school creation to first attendance | under 1 working day | Tenant events |
| Import success on first attempt | 80% of rows | Import jobs |
| Crash-free sessions (Android) | 99.5% | Crash reporting (India-region or self-hosted) |
| Sync success rate | above 99% | Sync results |
| Dead (undeliverable) notifications | under 1% | Delivery records |

**Events tracked (server-side, no personal data in event properties):** school_created, import_committed, attendance_submitted, absence_alert_sent, alert_delivered, alert_sms_fallback, marks_published, report_card_opened, message_sent, message_read, login_succeeded, otp_failed, consent_given, consent_withdrawn.

## 8. Pricing, go-to-market and pilot plan

**Pricing (to validate with the pilot).** Per student per year, about ₹100-150, with a minimum annual fee per school (about ₹5,000-10,000). SMS sold as prepaid credits at cost plus margin. Parents and students use the app free. Market quotes for Indian school ERPs run roughly ₹50-250 per student per year (vendor-published, unverified).

**Pilot plan**

1. One friendly school, free for 3-6 months, in exchange for weekly feedback and a testimonial.
2. Import real data, train teachers in school, run parallel with paper for two weeks.
3. Track the metrics in Section 7; fix the top five friction points before a second school.
4. Charge from the second school; launch before the next admissions season (February to April).

**Cost-aware start.** Run on free tiers during build and pilot; pay for always-on hosting, Play Console and DLT registration only when a real school is ready (see the earlier PRD budget, Section 12).

## 9. Assumptions, dependencies, risks and open questions

**Assumptions:** academic year runs April to March; average school has about 1,000 students and 2,000 guardians; most parents have an Android phone; schools can provide guardian mobile numbers; Azure or another India-region cloud is available.

**Dependencies:** DLT registration and approved templates (start in week 1, as approval takes days to weeks); Firebase project and SMS gateway account; Play Console account for distribution; legal review of the consent notice and data processing agreement; a pilot school.

| Risk | Mitigation |
| --- | --- |
| Teachers find the app slower than paper | Two-tap attendance, offline mode, in-school training, dashboard that flags missing submissions |
| Absence alerts miss the 5-minute target | Priority queue, SMS fallback after 3 minutes, alert-latency monitoring, second SMS gateway behind an abstraction |
| Cross-school data exposure | Database row-level security, tenant checks in code, automated leak tests, external security review |
| DPDP compliance gaps with children's data | Consent records, minimal data in notifications, India-region storage, legal review before launch |
| Free-tier limits (database pausing, no point-in-time recovery, sleeping workers) | Nightly dumps, a small paid baseline for the pilot, infrastructure as code for easy moves |
| Poor Hindi rendering in PDFs and on low-end devices | Bundled Devanagari fonts, device testing, golden tests |

**Open questions for you**

- [ ] Which boards and grading schemes does the pilot school use (CBSE, ICSE, state)?
- [ ] Does the class teacher approve marks, or only the Admin?
- [ ] Daily or period-wise attendance for the pilot?
- [ ] Should the Admin app also exist as a web portal, or Windows only for the MVP?
- [ ] Who is the pilot school, and when does its next term start?
- [ ] Who reviews the DPDP consent text (legal counsel)?
