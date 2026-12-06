# Vidyalaya (विद्यालय) — School Onboarding & Bulk Data Ingestion Guide

This comprehensive operational guide walks **Platform Operators (`SuperAdmin`)** and **School Principals / Administrators** through the end-to-end process of provisioning a new school tenant on Vidyalaya, handing over Principal credentials, establishing academic sessions, and safely migrating student and teacher rosters using pre-validated Excel/CSV data feeds.

> [!IMPORTANT]
> **Role Separation**: Creating new school tenants (`/platform/schools` and `/admin/onboard`) is restricted **exclusively to the Platform Operator (`SuperAdmin`)** via Email + Password + Platform Master PIN MFA. School Principals and School Admins never see `/admin/onboard` and instead configure their own already-provisioned school via **School Settings** (`/settings`), **Master Data Hub** (`/master-data`), and **CSV Bulk Import** (`/admin/import`).

---

## 1. Onboarding Architecture & Lifecycle

Vidyalaya is a multi-tenant school management platform built for CBSE, ICSE, and State Board schools. All operations are strictly multi-tenant isolated and fail-closed:

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                       5-PHASE ONBOARDING LIFECYCLE                          │
├─────────────────┬─────────────────┬──────────────────┬──────────────────────┤
│  1. Profile     │  2. Calendar    │  3. Classroom    │  4. Bulk Data Feed   │
│  & Affiliation  │  & Cut-Off      │  Hierarchy       │  (Dry-Run & Commit)  │
│  • School Name  │  • Session 2026 │  • Classes 1-12  │  • Students & Parents│
│  • CBSE Code    │  • Terms 1 & 2  │  • Sections A,B  │  • Staff & Teachers  │
│  • TimeZone     │  • 11:00 AM IST │  • Subjects      │  • Atomic Ingestion  │
└────────┬────────┴────────┬────────┴────────┬─────────┴──────────┬───────────┘
         ▼                 ▼                 ▼                    ▼
     [Tenant]      [AcademicYear]       [ClassRoom]          [Live DB]
     Created          Defined           Configured         100% Ready
```

* **Zero Data Loss Guarantee (`TEN-006`)**: All bulk imports require a dry-run validation pass before any records can be committed to live tables.
* **Formula Injection Sanitization (`TEN-008`)**: Spreadsheets containing formulas (`=`, `+`, `-`, `@`) are neutralized automatically.
* **Auditability (`AUD-001`)**: Every onboarding action, setting change, and import event is recorded into an append-only audit trail (`audit.audit_logs`).

---

## 2. Step-by-Step Onboarding Process

### Phase 1: Institutional Tenant Profile & Principal Provisioning (`/platform/schools` → `/admin/onboard`, `SuperAdmin` Only)

1. Open the Vidyalaya Web or Desktop App and sign in under **Staff Login** with your `SuperAdmin` email and password, then enter your **Platform Master PIN / Passphrase** when prompted.
2. From the **Platform Schools Console** (`/platform/schools`), click **Onboard New School** (`/admin/onboard`).
3. Fill in the **School Identification Details** and **Initial Principal Account**:
   * **Official School Name**: Full legal name (e.g., `Delhi Public School, Sector 4`).
   * **School Short Code**: 4 to 8 alphanumeric characters used in admission IDs (e.g., `DPS-SEC4`).
   * **Affiliation Board**: Choose from `CBSE (Central Board)`, `ICSE / CISCE`, `State Board`, or `IB`.
   * **Affiliation / Registration Number**: Board registration number (e.g., `CBSE-2130842`).
   * **Campus Address & Postal PIN**: Official campus location.
   * **Official Email & Phone** + **Initial Principal Details**: Name, login email, mobile, and optional temporary password (auto-generated if left blank).
4. Complete the wizard (`POST /api/v1/platform/schools`). Copy the **one-time Principal credentials** from the confirmation dialog and hand them over to the Principal — they will be required to set a new password on their first login (`/change-password`).

---

### Phase 2: Academic Calendar & Cut-Off Configuration

1. **Academic Session Name**: Enter the session cycle (e.g., `2026-2027`).
2. **Session Dates**:
   * **Start Date**: Usually `01-04-2026` (1st April).
   * **End Date**: Usually `31-03-2027` (31st March).
3. **Evaluation Terms**:
   * **Term 1 (Mid-Term)**: April to September (Weightage: 50%).
   * **Term 2 (Annual Final)**: October to March (Weightage: 50%).
4. **Daily Attendance Cut-Off Time**:
   * Set the daily morning attendance cut-off (Default: **`11:00 AM IST`**).
   * *Policy Enforcement*: After 11:00 AM, teachers cannot modify attendance without principal approval, and automatic absentee alerts are sent as app push notifications.
5. Click **Next: Classes & Sections**.

---

### Phase 3: Classroom Hierarchy & Sections Matrix

1. Select the grade levels operating at your campus:
   * **Primary**: Class 1 to Class 5
   * **Middle School**: Class 6 to Class 8
   * **Secondary**: Class 9 and Class 10
   * **Senior Secondary**: Class 11 and Class 12 (with Science, Commerce, and Arts streams)
2. Vidyalaya will automatically provision default sections (`Section A`, `Section B`, etc.) for each grade.
3. Click **Next: Data Feed Options** to enter bulk ingestion.

---

### Phase 4: Bulk Data Ingestion via CSV / Excel (`/admin/import`)

Vidyalaya provides a high-performance CSV/Excel ingestion pipeline matching backend endpoints `POST /api/v1/schools/current/imports/upload` and `POST /api/v1/schools/current/imports/{id}/commit`.

#### 1. Download Official CSV Templates
Download the ready-to-use template files located in the `templates/` folder:
* [`templates/students_import_template.csv`](file:///c:/Personal/Vidyalaya/templates/students_import_template.csv) — Students & Guardians
* [`templates/staff_import_template.csv`](file:///c:/Personal/Vidyalaya/templates/staff_import_template.csv) — Teachers & Staff
* [`templates/academic_structure_template.csv`](file:///c:/Personal/Vidyalaya/templates/academic_structure_template.csv) — Classes & Subjects

#### 2. Populate Records in Excel
Open the `.csv` template in Microsoft Excel or Google Sheets. Paste your existing school registers into the corresponding columns. Save or export as **CSV (Comma delimited) (*.csv)** with **UTF-8** encoding.

#### 3. Upload & Run Dry-Run Validation
* In Vidyalaya, select the entity type (`Students` or `Staff`).
* Drag and drop your `.csv` file.
* Keep **Perform Dry-Run Validation First** checked.
* Click **Run Dry-Run Validation**.

#### 4. Inspect & Fix Errors
* If the file has invalid rows (e.g., an invalid phone number or duplicate admission number), the wizard displays a row-by-row error table matching `tenancy.import_row_errors`:
  * **Row #**: The exact spreadsheet row containing the issue.
  * **Column**: Target field name.
  * **Error Code**: Machine code (e.g. `INVALID_PHONE_FORMAT`, `DUPLICATE_KEY`).
  * **Description**: Human-readable instruction.
  * **Raw Value**: The exact invalid string submitted.
* Click **Export Error Report (CSV)** to distribute errors back to your data entry team.
* Correct the file and re-upload.

#### 5. Commit to Database
Once dry-run validation reports **`0 Validation Errors`**, the **Commit Import to Live DB** button is unlocked. Click it to atomically enroll all students, generate user accounts, and link parents in PostgreSQL!

---

## 3. CSV Field Specifications & Rules

### Student Import Schema (`Students`)

| Column Name | Type | Mandatory? | Validation Rule / Regex | Description & Example |
| :--- | :--- | :---: | :--- | :--- |
| `AdmissionNumber` | Text | **Yes** | Unique per school, alphanumeric (`^[A-Za-z0-9\-\/]{3,30}$`) | School admission ID. E.g. `ADM-2026-001` |
| `FirstName` | Text | **Yes** | 1 to 100 characters | Student first name. E.g. `Aarav` |
| `LastName` | Text | **Yes** | 1 to 100 characters | Student surname. E.g. `Sharma` |
| `RollNumber` | Number | No | Positive integer (1-120) | Section roll number. E.g. `1` |
| `Class` | Text | **Yes** | Class name | Target grade. Missing classes are created during import. E.g. `Class 10` |
| `Section` | Text | **Yes** | Section name | Target section. Missing sections are created during import. E.g. `A` |
| `DateOfBirth` | Date | Technically optional; fill it | `YYYY-MM-DD`, `DD-MM-YYYY`, `YYYY/MM/DD`, or `DD/MM/YYYY` | Blank dates currently become `2015-01-01` during commit. E.g. `2010-08-15` |
| `Gender` | Text | No | `Male`, `Female`, `Other` recommended | Gender classification; blank values become `Other` |
| `GuardianName` | Text | No | 2 to 150 characters | Full name of parent/guardian. E.g. `Vikram Sharma` |
| `GuardianRelationship` | Text | No | Free text; `Father`, `Mother`, `Guardian`, `Other` recommended | Relationship to student |
| `GuardianMobile` | Text | No | 10-digit Indian phone (`^[6-9]\d{9}$`) or `+91` plus 10 digits | Finds/creates and links a guardian contact. This import does not create a parent login or PIN. E.g. `+919876543210` |
| `Address` | Text | No | Text up to 250 characters | Postal residential address |

---

### Staff & Teacher Import Schema (`Staff`)

| Column Name | Type | Mandatory? | Validation Rule / Regex | Description & Example |
| :--- | :--- | :---: | :--- | :--- |
| `EmployeeCode` | Text | **Yes** | Unique per school (`^[A-Za-z0-9\-]{3,20}$`) | Staff employee code. E.g. `EMP-002` |
| `FirstName` | Text | **Yes** | 1 to 100 characters | Teacher first name. E.g. `Sunita` |
| `LastName` | Text | **Yes** | 1 to 100 characters | Teacher surname. E.g. `Sharma` |
| `Email` | Text | **Yes** | Valid email (`^[^@\s]+@[^@\s]+\.[^@\s]+$`) | Login username. E.g. `sunita.sharma@dpsbokaro.com` |
| `Mobile` | Text | **Yes** | 10-digit Indian phone (`^[6-9]\d{9}$`) or `+91` plus 10 digits | Staff contact mobile. E.g. `+919876540002` |
| `Role` | Text | No, but recommended | `Teacher`, `SchoolAdmin`, `Principal`, `Accountant`, `Staff`, `Librarian`, `Clerk` | Unknown roles silently default to `Teacher` |
| `Designation` | Text | No | Text up to 100 characters | Official post. E.g. `Senior Class Teacher` |

### Guardian-only Import Schema (`Guardians`)

| Column Name | Type | Mandatory? | Validation Rule / Regex | Description & Example |
| :--- | :--- | :---: | :--- | :--- |
| `Mobile` | Text | **Yes** | 10-digit Indian phone (`^[6-9]\d{9}$`) or `+91` plus 10 digits; unique within the file | Guardian contact mobile |
| `FirstName` | Text | **Yes** | Non-empty | Guardian first name |
| `LastName` | Text | **Yes** | Non-empty | Guardian surname |
| `Email` | Text | No | Valid email if supplied | Guardian email |
| `Address` | Text | No | Free text | Postal address |

The Guardians-only import creates or updates contact records but does not link them to students. Use `GuardianName`, `GuardianRelationship`, and `GuardianMobile` on student rows when creating student links during import.

The importer supports CSV only. Fill the Excel template, then export each data sheet separately as **CSV UTF-8**. The current in-app CSV Import screen is a visual prototype and is not yet wired to the import API. The `academic_structure_template.csv` file is not supported by these import types; configure academic years, subjects, and other school setup separately.

---

## 4. Error Code Dictionary & Troubleshooting

| Error Code | Root Cause | How to Fix in Excel / CSV |
| :--- | :--- | :--- |
| `MISSING_HEADER` | A required column header is absent or misspelled. | Check the header row (Row 1). Ensure columns like `AdmissionNumber`, `FirstName`, `Class`, `Section` are spelled exactly as specified. |
| `MISSING_FIELD` | A required value is empty in a data row. | Locate the specified row number. Provide the missing first name, class, or admission number. |
| `DUPLICATE_IN_FILE` | Two rows contain the same `AdmissionNumber` or `EmployeeCode`. | Check for duplicate entries in your spreadsheet. Each student must have a unique admission ID. |
| `INVALID_PHONE` | Mobile number is not a valid 10-digit Indian number. | Ensure the number has exactly 10 digits and starts with 6, 7, 8, or 9. Remove spaces, dashes, or letters. |
| `INVALID_DATE` | Date value is invalid (e.g. `31-02-2012`). | Format dates as `YYYY-MM-DD` (e.g. `2012-02-28`) or `DD-MM-YYYY`. Ensure the calendar date actually exists. |
| `MAX_ROWS_EXCEEDED`| The uploaded file exceeds the 5,000-row batch limit. | Split large schools into batches (e.g., Primary batch, Secondary batch) of under 5,000 rows each. |
| `EMPTY_FILE` | The file has 0 bytes or contains no data lines. | Ensure the CSV file is saved with content before uploading. |

---

## 5. Tips for Working with Microsoft Excel

1. **Preventing Truncated Leading Zeroes in Phone Numbers**:
   * Excel sometimes strips the leading zero or converts numbers to scientific notation (e.g., `9.88E+09`).
   * Select the `GuardianMobile` column in Excel, right-click → **Format Cells → Text**.
2. **Saving as UTF-8 CSV**:
   * Go to **File → Save As**.
   * Under file format, choose **CSV UTF-8 (Comma delimited) (*.csv)**. This preserves Hindi and regional Indian names without question mark corruptions (`???`).
3. **Handling Quotes & Commas**:
   * If an address contains a comma (e.g., `"Sector 4, Bokaro"`), wrap the text in double quotes so it does not split into extra columns.

---

## 6. Privacy & DPDP Compliance Guidance

* **No Aadhaar Card Storage (`STU-004`)**:
  * In compliance with Indian Supreme Court and UIDAI regulations, **never** include full 12-digit Aadhaar numbers in student or staff CSV uploads.
  * If identification references are required, use school admission numbers or last-4 masked references.
* **Parental Consent Workflow (`STU-009`)**:
* Parent sign-in uses the configured PIN flow. Contact imports do not provision parent identities or PINs; complete that onboarding step separately.
