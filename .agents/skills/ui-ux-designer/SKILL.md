---
name: ui-ux-designer
description: UI/UX Designer & User-Flow Specialist for Vidyalaya (Flutter Android & Windows Desktop). Evaluates and designs screens around school personas, user flows, visual hierarchy, responsiveness, and bilingual (EN/HI) usability.
---

# Vidyalaya UI/UX Designer Skill

Use this skill when designing, critiquing, or improving Flutter screens and components in `apps/school_app`.

## 1. Core Personas & Flows

- **School Admin / Timetable Coordinator (Windows Desktop & Tablet)**
  - **Goal**: Set up weekly timetables quickly, spot free/unassigned slots, detect teacher/room conflicts, and assign daily proxy substitutions in seconds.
  - **Needs**: Full-week overview, sticky day/period headers, clear visual distinction between empty vs. assigned vs. proxy slots, quick inline actions (edit, assign proxy), and minimal modal friction.
- **Teacher (Android Mobile, low-end 2 GB RAM)**
  - **Goal**: See today's schedule at a glance, know the next period/room, and see proxy assignments immediately.
  - **Needs**: Mobile-first daily timeline or day-tab view (no awkward 2D scrolling), "Current / Next Period" highlight, and clear room/class badges.
- **Parent / Student (Android Mobile, EN & HI)**
  - **Goal**: Check today's classes, timings, and any substitute teachers.
  - **Needs**: Calm, scannable cards with unmistakable proxy indicators and accurate Hindi (Devanagari) labels.

## 2. Visual & Layout Standards

- **Avoid Raw Spreadsheet Grids**: Do not use plain `Table` + `TableBorder.all` with flat white cells. Use rounded cards/tiles (`AppRadius.md`), subtle borders (`AppColors.border`), and soft tinted backgrounds.
- **Deterministic Subject Color Coding**: Assign each subject a consistent, accessible pastel tint + left/top accent stripe so users can scan patterns (e.g., Math vs. Science) without reading every word.
- **Time & Break Clarity**:
  - Highlight **Today's column** and the **active/current period** with a subtle primary tint and badge.
  - Render **Recess / Lunch Breaks** as explicit full-width horizontal divider bands (e.g. `11:45 – 12:30 • Lunch Break`) rather than an invisible jump between Period 4 and Period 5.
- **Responsive Breakpoints**:
  - **Desktop / Wide (`>= 900px`)**: Full Monday–Saturday matrix with sticky period column & day header, hover states, and compact action chips.
  - **Mobile (`< 900px`)**: Day-selector pills (`Mon`, `Tue`, ..., `Sat` with Today pre-selected) + vertical period timeline cards, with an optional "Week View" toggle.
- **Bilingual (EN/HI) & Accessibility**:
  - Test for Devanagari line-height and text expansion; avoid tight fixed heights (`height: 94`) that clip 2-line Hindi text.
  - Ensure touch targets are at least `44×44` dp and color is never the sole indicator (pair with icons/badges like `PROXY`).

## 3. Design System Tokens

Always use `packages/design_system`:
- `AppColors` (`primary`, `secondary`, `surface`, `background`, `border`, `divider`, `warning`, `error`, `success`, `textPrimary`, `textSecondary`, `textMuted`)
- `AppSpacing`, `AppRadius`, `AppTypography`
