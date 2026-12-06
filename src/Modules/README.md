# Backend Domain Modules

Each module is an isolated vertical slice containing:
- `<Module>.Domain`: Entities, value objects, domain logic (no EF or ASP.NET dependencies).
- `<Module>.Contracts`: Public DTOs, interfaces, and integration events. **The only project other modules may reference.**
- `<Module>.Application`: CQRS commands, queries, validators, ports.
- `<Module>.Infrastructure`: Module DbContext, EF configurations, migrations (`<schema>.__ef_migrations`).
- `<Module>.Api`: Minimal API route mappings and permission policies.

### Modules:
1. `Identity` (WP3): Users, memberships, parent PIN and staff password login, JWT, device sessions.
2. `Tenancy` (WP4): Schools, academic years, classes, sections, CSV import.
3. `Records` (WP5): Students, guardians, staff, assignments, sensitive data, DPDP consent.
4. `Attendance` (WP6): Daily/period sessions, cut-off rules, audit, sync push/pull.
5. `Academics` (WP7): Exams, mark sheets, grade scales, QuestPDF report cards.
6. `Messaging` (WP8): In-app notifications, FCM push adapter, retries.
7. `Audit` (WP9): Append-only audit trail.
8. `Dashboard` (WP9): School admin dashboard and platform operator metrics.
