# Vidyalaya Flutter Applications

- `school_app`: Cross-platform Flutter client targeting:
  - **Android**: Minimum SDK 26 (Android 8.0+), optimized for 2 GB RAM budget devices (cold start < 3s).
  - **Windows Desktop**: 64-bit Windows 10/11 MSIX with adaptive `NavigationRail` and high-density data tables.

---

## Implemented Work Packages

### WP10: Flutter Client Monorepo & Core Infrastructure
- `packages/api_client`: OpenAPI HTTP client with JWT interceptor, client versioning, and auto token refresh.
- `packages/core`: Functional Result type, `AppFailure` error mapping, UUIDv7 generator.
- `packages/design_system`: Academic Indigo/Saffron Material 3 theme, responsive layouts (`ResponsiveScaffold`), and `OfflineBadge`.
- `packages/sync_engine`: Two-way offline sync manager (`/sync/push`, `/sync/pull`) with client change journal.
- `packages/l10n`: Bilingual English and Hindi (हिन्दी) localization.

### WP11: Role-Based Feature Screens
- **Classroom Attendance (`lib/features/attendance`)**:
  - `take_attendance_screen.dart`: Fast 2-tap exception toggle (`Present → Absent → Late → HalfDay → Present`), summary counters, cut-off time warning, optimistic sync.
  - `attendance_history_screen.dart`: Monthly attendance calendar, CBSE 75% threshold compliance gauge, student profile.
- **Marks Entry & Academics (`lib/features/marks`)**:
  - `marks_entry_screen.dart`: Subject teacher grading grid, max/passing marks validation, Absent (`AB`) and Exempt (`EX`) toggles, draft saving, and approval submission.
  - `marks_approval_screen.dart`: Principal / Class Teacher review, class average, pass rate, CBSE 9-point grade distribution bar charts, and one-tap publish.
- **Parent Portal (`lib/features/parent_portal`)**:
  - `child_dashboard_screen.dart`: Multi-child switcher pills, real-time attendance status alert banner, cumulative attendance gauge, latest exam grade.
  - `report_card_view_screen.dart`: Official CBSE Report Card viewer (matching QuestPDF layout), subject breakdown table, attendance during term, teacher remarks, and PDF download.
- **Messaging & Notices (`lib/features/messaging`)**:
  - `inbox_screen.dart`: Notification feed for circulars and absence alerts, read/unread filters, and one-tap delivery acknowledgment (`COM-005`).
  - `circular_composer_screen.dart`: Broadcast composer with audience selector (whole school, classes, staff), and Critical Emergency broadcast toggle (direct SMS fallback).
- **Admin Console, Onboarding & CSV Data Feed (`lib/features/admin`)**:
  - `school_onboarding_wizard_screen.dart`: Guided 4-step onboarding wizard for new school tenants (School identity & CBSE/ICSE board code, academic calendar & cut-off, classroom hierarchy & section matrix, and initial data feed link).
  - `csv_import_wizard_screen.dart`: Bulk data feed wizard (`TEN-006` to `TEN-010`) featuring entity picker (`Students`, `Staff`, `Guardians`), sample CSV download, dry-run validation with row-by-row error inspection table (`tenancy.import_row_errors`), error log export, and atomic database commit.
  - `dashboard_screen.dart`: Operational metrics (today's attendance %, missing section submissions alert banner, unpublished mark sheets counter, delivery rate, quick navigation chips).
  - `school_settings_screen.dart`: Attendance cut-off time picker (11:00 AM default), monthly SMS budget consumption gauge, and bilingual language toggle.
