# School Import Templates

`school_onboarding_import_templates.xlsx` contains four sheets: Instructions, Students, Staff, and Guardians. The three data sheets have only the supported importer headers, with dropdown validation for student gender/relationship and staff role. Matching UTF-8 CSV header files are also provided.

## Import workflow and current limits

- The backend accepts one CSV file per import. Fill one sheet, then export that sheet as **CSV UTF-8** and upload it as Students, Staff, or Guardians. The backend does not accept `.xlsx` files.
- The current Flutter CSV Import screen is a visual prototype; its upload, validation, commit, and template-download buttons are not connected to the import API yet.
- The backend route is `POST /api/v1/schools/current/imports/upload`, with the `type` value `Students`, `Staff`, or `Guardians`; dry-run defaults to true. Each upload is limited to 5 MB and 5,000 data rows.
- A student row can create/find and link a guardian when `GuardianMobile` is supplied. A separate Guardians import creates contact records but does not link them to students.
- These imports do not create parent login identities or PINs. Parent account/PIN provisioning is separate.
- Class and section names in student rows are created when missing. Keep spelling and capitalization consistent throughout a file.
- Although `DateOfBirth` is not a parser-required column, the commit path currently substitutes `2015-01-01` when it is blank. Fill it for every student until that behavior is corrected.
- The older `academic_structure_template.csv` is not supported by these three import types. Academic years, subjects, and other school setup data must be configured separately.

## Supported columns

| Sheet/import | Required columns | Optional columns |
| --- | --- | --- |
| Students | `AdmissionNumber`, `FirstName`, `LastName`, `Class`, `Section` | `RollNumber`, `DateOfBirth`, `Gender`, `GuardianName`, `GuardianRelationship`, `GuardianMobile`, `Address` |
| Staff | `EmployeeCode`, `FirstName`, `LastName`, `Email`, `Mobile` | `Role`, `Designation` |
| Guardians | `Mobile`, `FirstName`, `LastName` | `Email`, `Address` |

Phone numbers must be a 10-digit Indian mobile beginning with 6–9, optionally prefixed with `+91`. Accepted staff roles are `Teacher`, `SchoolAdmin`, `Principal`, `Accountant`, `Staff`, `Librarian`, and `Clerk`.
