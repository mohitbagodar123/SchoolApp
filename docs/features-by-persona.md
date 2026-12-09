# Vidyalaya — Features by User Persona

This document catalogs every feature currently implemented in the Vidyalaya Flutter client (`apps/school_app`), organized by user persona and derived directly from `AppRouter` (`apps/school_app/lib/core/router/app_router.dart`), `ShellScreen` (`apps/school_app/lib/features/shell/presentation/shell_screen.dart`), and each feature module.

---

## Persona Overview & Role Routing

| Persona | `AuthState` Role Check | Home Route | Navigation Workspaces |
| :--- | :--- | :--- | :--- |
| **Principal / School Admin** | `role` = `schooladmin` / `principal` (`isAdmin`) | `/dashboard` | Dashboard, Students, Academics, Staff, Finance, Concerns, Inbox, Setup |
| **Teacher** | `role` = `teacher` (`isTeacher`) | `/teacher` | My Classes, Attendance, Marks, Homework, Timetable, Concerns, Inbox |
| **Parent** | `role` = `parent` (`isParent`) | `/parent` | My Child, Homework, Leave, Concerns, Fees, Calendar, Inbox, Settings |
| **SuperAdmin** | `role` = `superadmin` (`isSuperAdmin`) | `/platform/schools` | Platform Schools, School Onboarding Wizard, CSV Import Wizard |

---

## 1. Cross-Persona & Shell Capabilities

Available across **Principal / School Admin**, **Teacher**, and **Parent** inside `ShellScreen`:

- **Authentication & Security**:
  - Staff/Admin email + password login (with MFA challenge support) and Parent **Mobile + PIN** login (`/login`).
  - Mandatory password change flow (`/change-password`) and Parent PIN change dialog.
  - Multi-school membership switcher (`_showSwitchSchoolDialog`) when a user belongs to multiple schools.
  - Automatic inactivity monitor (`InactivityMonitor`).
- **Global Omni-Search (`Ctrl+K` / `Cmd+K`)**:
  - Instant search dialog (`OmniSearchDialog`) across Students, Staff, Classes, Invoices, and quick Navigation Actions.
- **Bilingual Localization (`EN` / `हिं`)**:
  - Live toggle between **English** and **Hindi (Devanagari)** in the AppBar (`localeProvider`).
- **Theme Switcher**:
  - Light / Dark mode toggle (`themeModeProvider`).
- **Offline-First Sync Engine**:
  - Live `OfflineBadge` in the AppBar showing pending offline records, manual sync trigger, and a Sync Review dialog for records needing attention (`SyncManager`).
- **Real-Time Notifications**:
  - Unread badge on the notifications icon and floating snackbar alerts with deep-link navigation to `/inbox` or the target route.

---

## 2. Principal / School Admin Features

### Dashboard (`/dashboard`)
- **Executive School Dashboard** (`DashboardScreen`): School-wide KPIs, attendance/academic/financial overview, and quick actions.

### Students Workspace
- **Student Directory & Admissions** (`/students` — `StudentsDirectoryScreen`):
  - Browse, search, and filter enrolled students.
  - **Student Admission Dialog** (`StudentAdmissionDialog`) for enrolling new students.
  - **Student 360° Profile Sheet** (`Student360Sheet`) with full student details, attendance, marks, and guardian contacts.
- **Certificate Management** (`/certificates` — `CertificateManagementScreen`):
  - Generate and manage Transfer Certificates (TC), Bonafide, and Character certificates for students.
- **Academic Session Closeout** (`/session-closeout` — `SessionCloseoutScreen`):
  - End-of-year student promotion, detention, and session closeout workflows.
- **Student Leave Requests** (`/leave` — `LeaveRequestsScreen`):
  - View and manage student leave applications.

### Academics Workspace
- **Timetable & Proxy Substitution** (`/timetable` — `TimetableScreen`):
  - **Class Timetable** tab: Weekly period matrix (`TimetableDesktopMatrix` / `TimetableMobileTimeline`) and slot editing (`SlotEditDialog`, `TimetableScheduleConfigDialog`).
  - **Teacher Schedule** tab: Period-by-period view per teacher (`TeacherScheduleView`).
  - **Daily Substitutions** tab: Assign proxy/substitute teachers for absent staff (`SubstitutionsTabView`, `SubstitutionAssignDialog`, `SubstitutionRosterCard`).
- **Marks Approval** (`/marks/approval` — `MarksApprovalScreen`):
  - Review submitted subject marks (`MarksReviewModal`, `AcademicFilterBar`), approve/publish results, or reopen mark sheets for corrections (`ReopenSheetDialog`).
- **Cards & Report Cards Hub** (`/admit-cards` — `AdmitCardsHubScreen`):
  - **Exam Admit Cards** tab: Preview and bulk-download CBSE exam hall tickets (`AdmitCardPreviewCard`).
  - **Student ID Cards** tab: Preview and bulk-download student identity cards (`IdCardPreviewCard`).
  - **Report Cards** tab: Preview and bulk-download QuestPDF-generated report cards (`ReportCardPreviewCard`).
- **School Calendar** (`/calendar` — `SchoolCalendarScreen`):
  - View and manage academic events, holidays, and exam dates.
- **Homework** (`/homework` — `HomeworkScreen`):
  - View homework across classes.

### Staff Workspace
- **Staff Attendance Board** (`/staff-board` — `PrincipalStaffBoardScreen`):
  - **Daily Board** tab: Real-time staff check-in/attendance status.
  - **Overrides** tab: Manual attendance overrides.
  - **Staff Leaves** tab (`/staff-leaves`): Review and approve/reject staff leave requests.
- **Payroll** (`/payroll` — `PayrollScreen`):
  - Monthly staff salary processing, payslip generation, and payroll management.

### Finance Workspace
- **Fee Ledger & UPI** (`/fees` — `FeesScreen`):
  - **Invoices & Collections** tab: Executive summary (`FeeExecutiveSummary`), class leaderboard (`FeeClassLeaderboard`), student fee invoices (`FeeInvoiceCard`), **Counter Payment** (`CounterPaymentDialog`), **Cash Counter Session** management (`CashCounterSessionDialog`), and **UPI Payment** (`UpiPaymentDialog`).
  - **Fee Structures** tab: Create and edit class-wise fee structures (`FeeStructuresTabView`, `FeeStructureEditorDialog`).
- **Financial Growth & Expenses** (`/finance/growth` — `FinancialGrowthScreen`):
  - Record school expenses and visualize Fee vs. Salary & Profit growth charts (`ProfitGrowthChart`).

### Communication & Concerns
- **Concerns** (`/concerns`, `/concerns/:id` — `ConcernsListScreen`, `ConcernDetailScreen`):
  - View, respond to, and resolve parent/student concerns and support tickets.
- **Inbox & Circulars** (`/inbox`, `/compose` — `InboxScreen`, `CircularComposerScreen`):
  - Read notifications/messages and compose & broadcast school circulars (`CircularComposerScreen`) to targeted classes, staff, or parents.

### Setup Workspace
- **Master Data Hub** (`/master-data` — `MasterDataHubScreen`):
  - **Teachers** tab (`StaffTabView`, `AddStaffDialog`, `StaffCredentialsDialog`, `TeacherAllocationDialog`): Manage staff accounts, credentials, and subject/class allocations.
  - **Classes** tab (`ClassesTabView`, `AddClassDialog`, `AddSectionDialog`): Manage classes and sections.
  - **Subjects** tab (`SubjectsTabView`, `AddSubjectDialog`): Manage curriculum subjects.
  - **Exams** tab (`ExamsTabView`, `ExamScheduleDialog`, `ExamClassDatesheetTable`, `ExamScheduleMatrixTable`): Configure exams and datesheets.
- **CSV Bulk Import Wizard** (`/admin/import` — `CsvImportWizardScreen`):
  - Bulk import students, staff, and master data via CSV upload with validation.
- **School Settings** (`/settings` — `SchoolSettingsScreen`):
  - Configure school profile, signature capture (`SignatureCaptureDialog`), academic preferences, and app settings.

---

## 3. Teacher Features

### My Classes (`/teacher`)
- **Teacher Dashboard** (`TeacherDashboardScreen`): Assigned classes, today's schedule, pending tasks (attendance, marks), and quick actions.

### Attendance Workspace
- **Class Attendance** (`/attendance`, `/attendance/take` — `TakeAttendanceScreen`):
  - Daily roll call (Present / Absent / Late) with **offline-first** local Drift storage and automatic background sync.
  - **Attendance History** (`/attendance/history` — `AttendanceHistoryScreen`): View individual student attendance records.
- **My Check-In** (`/staff-attendance` — `StaffCheckInScreen`):
  - Teacher self check-in / check-out (with geolocation support).
- **Student Leaves** (`/leave` — `LeaveRequestsScreen`):
  - View and act on student leave requests for assigned classes.

### Marks & Academics Workspace
- **Marks Entry** (`/marks/entry` — `MarksEntryScreen`):
  - Enter and submit student marks by class, section, exam, and subject (`AcademicFilterBar`, `StudentMarkCard`, `MarksStatsBanner`) with offline support.
- **Session Closeout** (`/session-closeout` — `SessionCloseoutScreen`):
  - Participate in class promotion / session closeout workflows.
- **Homework** (`/homework` — `HomeworkScreen`):
  - Create, assign, and track homework for classes.

### Timetable & Calendar Workspace
- **Timetable** (`/timetable` — `TimetableScreen`):
  - View class timetable, personal **Teacher Schedule**, and **Daily Substitutions**.
- **School Calendar** (`/calendar` — `SchoolCalendarScreen`):
  - View school holidays, events, and exam dates.

### Communication
- **Concerns** (`/concerns`, `/concerns/:id`): View and respond to parent concerns.
- **Inbox** (`/inbox`): Receive school circulars and notifications.

> **Restricted for Teachers** (enforced by `AppRouter`): `/dashboard`, `/master-data`, `/admin/import`, `/admin/onboard`, `/marks/approval`, `/fees`, `/finance/growth`, `/staff-board`, `/staff-leaves`, `/payroll`, `/certificates`.

---

## 4. Parent Features

### My Child (`/parent`)
- **Child Dashboard** (`ChildDashboardScreen`):
  - **Multi-Child Selector** (`ParentChildSelector`): Switch between enrolled children.
  - **Attendance Calendar** (`AttendanceCalendarCard`): Visual monthly attendance summary.
  - **Child Timetable** (`ChildTimetableCard`): Daily/weekly class schedule.
  - **Homework Streak** (`HomeworkStreakCard`): Homework completion tracking.
  - **Subject Performance** (`SubjectPerformanceCard`): Subject-wise marks/grade overview.
- **Report Card Viewer** (`/parent/report-card` — `ReportCardViewScreen`):
  - View and download/print official PDF report cards (`PdfPreviewDialog`).
- **Admit Cards** (`/admit-cards` — `AdmitCardsHubScreen`):
  - View and download exam hall tickets / admit cards for their child.

### Daily & Academic Tracking
- **Homework** (`/homework` — `HomeworkScreen`):
  - View assigned homework and due dates for each child.
- **Leave Requests** (`/leave` — `LeaveRequestsScreen`):
  - Submit and track student leave applications.
- **School Calendar** (`/calendar` — `SchoolCalendarScreen`):
  - View upcoming school holidays, events, and exam schedules.

### Fees & Payments
- **Fees & UPI Payment** (`/fees` — `FeesScreen`):
  - View pending/paid fee invoices (`FeeInvoiceCard`) and pay online via **UPI Payment** (`UpiPaymentDialog`).

### Communication & Account
- **Concerns** (`/concerns`, `/concerns/:id` — `ConcernsListScreen`, `ConcernDetailScreen`, `RaiseConcernSheet`):
  - Raise new concerns/queries to the school and track responses.
- **Inbox** (`/inbox` — `InboxScreen`):
  - Receive school circulars, fee reminders, attendance alerts, and announcements.
- **Settings** (`/settings` — `SchoolSettingsScreen`) & **Change PIN**:
  - Manage app language/theme preferences and update Parent login PIN.

> **Allowed Routes for Parents** (enforced by `AppRouter`): `/parent`, `/parent/report-card`, `/homework`, `/leave`, `/fees`, `/calendar`, `/inbox`, `/concerns`, `/concerns/:id`, `/settings`, `/admit-cards`.

---

## 5. SuperAdmin (Platform) Features

Enforced by `AppRouter` (`isSuperAdmin` routes outside `ShellScreen`):
- **Platform Schools Management** (`/platform/schools` — `PlatformSchoolsScreen`): Manage all onboarded tenant schools on the platform.
- **School Onboarding Wizard** (`/admin/onboard` — `SchoolOnboardingWizardScreen`): Provision and configure new school tenants.
- **CSV Bulk Import** (`/admin/import` — `CsvImportWizardScreen`): Import initial school data for a tenant (`?schoolId=...`).
