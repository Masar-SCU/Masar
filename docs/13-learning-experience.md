# 13 — Learning Experience Specification

**Document owner:** Yousef Khaled · **Contributors:** Mazen, Ziad, Abdelrahman · **Status: Created <2026-11-15> (atomic roadmap revision)**

---

## 1. Design Principles

Masar is an academic career navigation and mastery platform built specifically for Egyptian computer science students. The learning interface adapts modern, evidence-backed micro-learning interaction patterns (bite-sized lessons, clear visual progression, immediate feedback, and positive daily habit formation) while adhering strictly to academic integrity and ethical software engineering.

### Core Principles

1. **Original Identity & Voice:** Masar develops its own visual identity, bespoke color palette, and original mascot character (designed by Yousef Khaled; see [OD-3](15-open-decisions.md#od-3)). Under no circumstances does Masar copy, mimic, or reference third-party commercial mascots, trademarks, trademarked sounds, or proprietary trade dress (e.g., Duolingo's owl or green palette). The platform name, tone, and visual elements stand entirely on their own.
2. **Formative, Never Punitive:** Learning software engineering requires experimentation, hypothesis testing, and learning from syntax and logical errors. The system never locks students out, imposes cooldown delays, or uses punitive "hearts" or "lives" mechanics. Mistakes are treated as essential learning signals, immediately answered with clear explanatory feedback and re-queued for practice.
3. **Respect Learner Time and Cognitive Load:** Micro-lessons are scoped to 3–8 minutes. Screens are free of visual clutter, promotional banners, or unnecessary animations. The UI emphasizes clarity, readability of code, and single-task focus.
4. **Transparent Mastery:** Progression is never an arbitrary score. Every step along the path is mathematically linked to an underlying skill graph and verifiable competence, visibly advancing continuous career readiness.
5. **Universal Accessibility:** Accessibility is not an afterthought. Joyful interactions and celebration animations must not compromise usability for students with motor, cognitive, visual, or vestibular impairments.

---

## 2. Information Architecture

Masar adopts a mobile-first, responsive information architecture. The primary navigation is structured around five core views accessible via a persistent bottom navigation bar on mobile and a streamlined left-hand sidebar on tablet and desktop viewports.

```mermaid
graph TD
    Root[Masar App Shell] --> PathTab[1. Path: Atomic Learning Road]
    Root --> PracticeTab[2. Practice: Spaced Review Queue]
    Root --> CareerTab[3. Career: Gap Analysis & Readiness]
    Root --> MentorTab[4. Mentor: Context-Aware AI Chat]
    Root --> ProfileTab[5. Profile: Settings, Goals & Analytics]
    
    PathTab --> LessonPlayer[Lesson Player: Focus Mode]
    PathTab --> UnitGuidebook[Unit Guidebook: Concepts Summary]
    PathTab --> CheckpointView[Checkpoint Assessment]
    
    PracticeTab --> ReviewSession[Review Practice Session]
    
    CareerTab --> WhatIfSim[What-If Career Simulator]
    CareerTab --> InternshipCheck[Internship Readiness Checklist]
```

### Primary Views

1. **Path (`/path`):** The primary daily home screen. Displays the vertical winding roadmap of learning units, active and locked atoms, Unit Checkpoints, and Stage Capstone Projects.
2. **Practice (`/practice`):** Dedicated spaced-repetition hub. Houses the 5-box Leitner review queue (intervals: 1, 3, 7, 14, 30 days), showing atoms due for review, shaky concepts needing reinforcement, and completed review statistics.
3. **Career (`/career`):** Overview of committed target career, match fit breakdown, track switcher, continuous readiness gauge, "What-If" simulator, and internship checklist. A prominent action link navigates to the dedicated **Gap Analysis (`/gap-analysis`)** view, which hosts the full filterable skill gap table with search, category filters, atom counts, and the explainability "Why?" panel.
4. **Mentor (`/mentor`):** Retrieval-augmented AI conversational mentor. Grounded exclusively in the student's profile, active gaps, and authored learning atoms with deep-linking back to specific lessons.
5. **Profile (`/profile`):** Personal dashboard, streak calendar, weekly study goal settings (hours/week), notification preferences, account management, and privacy disclosures.

### Desktop Responsive Adaptations & Breakpoints

To ensure fluid scaling across viewports without crushing the primary center column, Masar specifies four explicit layout tiers:

| Breakpoint Tier | Viewport Width | Layout Architecture | Center Column Behavior |
|---|---|---|---|
| **Mobile** | $< 768\text{ px}$ | Single-column stacked stream, fixed bottom navigation bar, floating action sheet | Fluid (100% width, 16px side padding) |
| **Tablet** | $768\text{ px} - 1023\text{ px}$ | Two-column layout: left icon/nav rail (80px) + fluid center path | Fluid ($688\text{ px} - 943\text{ px}$) |
| **Desktop** | $1024\text{ px} - 1279\text{ px}$ | Three-column layout: left nav (240px) + fluid center path + companion stats rail (280px) | Fluid ($504\text{ px} - 759\text{ px}$) |
| **Wide Desktop** | $\ge 1280\text{ px}$ | Three-column layout: left nav (240px) + centered fixed path (720px) + companion stats rail (320px) | Fixed maximum (720px centered) |

- **Left Column (240 px at $\ge 1024\text{ px}$):** Persistent brand header and exactly 5 navigation items (`Path`, `Practice`, `Career`, `Mentor`, `Profile`). `Sign Out` lives inside `/profile` (Privacy & Account card) rather than cluttering the sidebar.
- **Center Column (Fluid, max 720 px):** The primary view content (`Path`, `Practice`, `Career`, or `Mentor`).
- **Right Companion Panel (280–320 px at $\ge 1024\text{ px}$):** Compact top inline stats row (target career %, streak flame, XP bolt — no hearts/lives) plus at most 3 stacked cards:
  - Weekly study goal card (e.g., 3.5 / 5.0 hours completed this week, daily equivalent pace, and streak freeze shields).
  - Reviews due today badge (with single `Review Now` trigger).
  - Overall career readiness mini-gauge and 7-day delta (with `View Gap Analysis` link).
- **Mobile Condensed Stats Bar ($< 768\text{ px}$):** Displays target career %, streak, XP, and due reviews on `/path`; collapses to a compact chip on other views.
- **Light & Dark Theme Modes:** Light mode is the default (`:root`), with Dark mode toggled via Tailwind `darkMode: 'class'` (persisted in `localStorage` under `masar-theme` with an inline boot script to prevent flash of unstyled content).

---

## 3. Path Screen Specification

The Path screen represents the curriculum as a vertical, winding river of interactive nodes organized into discrete thematic Units.

```text
+-------------------------------------------------------------------+
|  [Streak: 12 🔥]   [XP: 1,450 ⚡]   [Backend: 68% 🎯]   [(20m) ⭕] |
+-------------------------------------------------------------------+
|                                                                   |
|   =================== UNIT 1: RELATIONAL MODELING =============   |
|   [Progress: 4/8 Atoms]                          [📖 Guidebook]   |
|   =============================================================   |
|                                                                   |
|                             ( * )  1.1 Tables & Keys (Learned)    |
|                            /                                      |
|                          ( * )    1.2 Primary vs Foreign (Learned)|
|                            \                                      |
|                             (▶)   1.3 One-to-Many Relationships   |
|                            /      +-----------------------------+ |
|                           |       |  [ START LESSON (+15 XP) ]  | |
|                           |       +-----------------------------+ |
|                         (   )     1.4 Many-to-Many & Joins (Lock) |
|                           \                                       |
|                            (   )  1.5 Normalization 1NF-3NF (Lock)|
|                             \                                     |
|                             [🏆]  Unit Checkpoint: SQL Basics     |
|                                                                   |
+-------------------------------------------------------------------+
```

### Visual Node Hierarchy and States

To comply with accessibility requirements (WCAG 2.1 SC 1.4.1), node states are **never conveyed by color alone**. Each state combines a distinct shape, icon, border, label, and accessible aria attributes:

| State | Icon / Glyphs | Visual Styling | Interaction | Aria Label |
|---|---|---|---|---|
| `learned` | Checkmark (`✓`) | Solid brand accent fill, solid border | Click opens review modal | "Completed atom: {title}. Mastery confirmed." |
| `assumed` | Double check (`✓✓`) | Soft muted tint, dotted border | Click shows placement bypass note | "Assumed known via placement: {title}." |
| `current` | Play arrow (`▶`) | Animated glowing border, pulsating start bubble | Click launches Lesson Player | "Current atom: {title}. Ready to start." |
| `available`| Open circle (`○`) | White/light background, high-contrast solid border | Click launches Lesson Player | "Available atom: {title}." |
| `shaky` | Alert dot (`!`) | Amber badge indicator, warning icon | Click prioritizes in review queue | "Needs review: {title}. Failed in recent session." |
| `locked` | Padlock (`🔒`) | Muted gray background, dashed outline | `aria-disabled="true"` (stays focusable for prerequisite tooltip) | "Locked atom: {title}. Requires {prerequisites}." |

### Path Elements & Special Nodes

1. **Unit Banners:** Header separating curriculum units. Displays Unit eyebrow/title and a single `Guidebook` button (opens a modal summarizing key syntax and mental models), keeping the banner uncluttered. Unit checkpoints are launched directly from the hexagonal milestone node at the bottom of the unit.
2. **Current Atom Sticky Bubble:** A floating, high-visibility "START LESSON" callout pins directly adjacent to the student's active atom. Tapping anywhere on the active node or bubble launches the lesson immediately.
3. **Unit Checkpoints:** Distinct hexagonal shield nodes located at the terminus of each Unit (evaluating 3–5 atoms with 8 exercises). Passing with $\ge 75\%$ (6/8 correct, per `docs/05-features-mvp.md` §5.2) verifies the unit concepts, promotes unverified assumed atoms in that unit to `verified = true`, unlocks downstream units, and awards +50 XP.
4. **Stage Capstone Project Nodes:** Distinct diamond-shaped milestone nodes positioned at the terminus of each Stage (Foundations, Core, Advanced, Job-ready). Capstone projects require building portfolio artifacts (e.g., "Build a REST API with Auth"). Submitting an accepted project satisfies stage completion criteria, feeds the internship readiness checklist, and awards +100 XP.
5. **DOM Virtualization:** To guarantee 60 fps smooth scrolling on mobile devices across long roadmaps containing hundreds of nodes, the path view renders only the current unit plus two adjacent units above and below ($\pm 2$ units). Offscreen units are unmounted and replaced with placeholder spacer divs.

---

## 4. Lesson Player Specification

The Lesson Player is an immersive, distraction-free environment that maximizes focus during 3–8 minute study sessions.

### Layout and Screen Anatomy

```text
+-------------------------------------------------------------------+
|  [✕ Exit]  [====              Progress: 3/7              ====]    |
+-------------------------------------------------------------------+
|                                                                   |
|  QUESTION 3 OF 7 · RELATIONAL DATABASES                           |
|                                                                   |
|  Which constraint ensures that a foreign key in table `orders`    |
|  cannot reference a non-existent row in table `customers`?        |
|                                                                   |
|  ( )  UNIQUE constraint                                           |
|  ( )  CHECK (customer_id > 0)                                     |
|  ( )  FOREIGN KEY REFERENCES customers(id)                        |
|  ( )  NOT NULL constraint                                         |
|                                                                   |
+-------------------------------------------------------------------+
|  [ Bottom Action Bar: CHECK ANSWER (Enter) ]                      |
+-------------------------------------------------------------------+
```

### Exercise Types Supported

The platform supports 8 canonical structured exercise types (`docs/07-api-contract.md` §9):

1. **Multiple Choice (`multiple_choice`):** Clear question stem, code formatting blocks where applicable, 3–4 distinct options navigated via `Tab` and selected via `Enter` or `Space`. (Direct character key shortcuts `1`–`9` are explicitly omitted across all exercise tiles to comply with WCAG 2.1 SC 2.1.4 Character Key Shortcuts).
2. **Code Blank Fill-In (`fill_blank_tokens`):** Short snippet with token drop target / choices (e.g., `SELECT * FROM users ___ age > 21;` with choice chip `WHERE`). Fully operable via keyboard navigation and focus management.
3. **True / False Code (`true_false_code`):** Targeted code snippet or statement evaluated as true or false.
4. **Parsons Problems / Token Reordering (`reorder_tokens`):** 4–6 lines or tokens of jumbled code that the student reorders into syntactically and logically correct sequence. Fully operable via drag-and-drop as well as accessible "Move Up" / "Move Down" buttons or `Alt + ArrowUp / ArrowDown` shortcuts.
5. **Match Pairs (`match_pairs`):** Concept or syntax pairing matching left terms to right definitions.
6. **Predict Output (`predict_output`):** Execution snippet where student predicts the runtime output or returned rows.
7. **Code Syntax Debugger / Spot the Defect (`spot_defect`):** A 4–8 line code snippet where the student identifies the line containing a syntax or logical defect. Full keyboard alternative is provided per WCAG 2.1 SC 2.1.1: navigate through lines using Up/Down arrow keys, and select/mark the target line with Enter or Space.
8. **Multi-Select (`multi_select`):** Question with multiple applicable options, submitted together.

### Interaction Flow & Result Sheets

1. **Focus Mode:** Navigation bars and distraction elements are completely hidden. The persistent top header hosts the exercise progress bar, a fixed **Report Problem** icon flag button (accessible at all times, independent of answer state), and `✕ Exit` which opens a non-punitive confirmation dialog ("Leave lesson? Your progress on this atom will not be saved").
2. **Immediate Local Grading:** Upon clicking `Check Answer` (or pressing `Enter`), the browser evaluates the response in memory against the pre-loaded unit bundle in < 50 ms.
3. **Sliding Result Sheet:** A bottom sheet animates into view using locked Design System tokens:
   - **Correct:** Tokenized success card (design token `success` / `#15803D`) with checkmark icon, bold "Excellent!" or "Spot on!", short explanatory snippet explaining *why* it is correct, and a primary `Continue` button.
   - **Incorrect:** Tokenized error card (design token `error-700` / `#B91C1C`) with alert icon, honest "Not quite" heading, detailed explanation identifying the misconception, and a primary `Try Again` / `Continue` button.
4. **Mistake Re-Queue & Resolution Loop:**
   - Incorrectly answered exercises are **never failed permanently**. The item is returned to the end of the active session queue.
   - Up to 2 retries are permitted per exercise (maximum 3 attempts total).
   - If an exercise is missed on attempt 3, the worked step-by-step solution is displayed, and the item is marked `unresolved` for targeted follow-up.
   - The lesson concludes once all exercises are resolved or have reached the 3-attempt cap.
5. **Live Region Announcements:** Result states are coupled to an `aria-live="assertive"` container so screen readers immediately announce evaluation outcomes ("Correct. Next exercise ready" or "Incorrect. Explanation: ...").

### Lesson Completion Screen

Upon finishing the final exercise, the player transitions to a celebration summary:

- **XP Earned Card:** Base XP (+15 XP) plus First-Try Accuracy Bonus (+5 XP if first-pass accuracy $\ge 80\%$ and all items resolved).
- **Streak Status:** Flame counter incrementing with celebration animation, triggered by completing any qualifying XP-earning session today.
- **Readiness Impact:** Real-time continuous readiness update: *"Backend Readiness: 64.2% $\to$ 64.6% (+0.4%)"*.
- **Review Schedule:** Next scheduled review appearance displayed: *"Added to Spaced Review: Due in 1 day"*.
- **Primary CTA:** "Continue Path" button navigating back to the updated roadmap with the next atom highlighted.

---

## 5. Reworked Onboarding Flow

The onboarding sequence guides new students from initial registration to their very first micro-lesson within a single cohesive, encouraging flow. It preserves the established 5-step model (FR-00) while integrating optional placement, readiness preview, and weekly study habit commitments.

```mermaid
sequenceDiagram
    autonumber
    actor S as Student
    participant UI as Onboarding Wizard
    participant API as .NET Backend
    participant AI as FastAPI Recommendation
    
    S->>UI: Register Account
    UI->>S: Step 1: Career Interests (22 Likert Items, ≤ 4 min)
    S->>UI: Submits Preferences
    UI->>S: Step 2: Academic Profile (Year, Courses, Skill Levels, ≤ 3 min)
    S->>UI: Submits Academic History
    UI->>S: Step 3: Optional Placement Assessment (≤ 5 min)
    alt Student Takes Placement
        S->>UI: Answers Diagnostic Exercises (up to 8 items)
        UI->>API: Post Placement Responses
        API->>UI: Returns Calibrated Skill Bands
    else Student Skips Placement
        S->>UI: Clicks "Skip for Now"
    end
    UI->>AI: Fetch Career Matches
    AI-->>UI: Ranked Careers (Learned Ranker + Constraints)
    UI->>S: Step 4: Career Fit & Target Selection (≤ 2 min)
    S->>UI: Selects Target Career (e.g., Backend Developer)
    UI->>S: Preview Compact Readiness Summary Card
    S->>UI: Advances to Step 5
    UI->>S: Step 5: Weekly Goal (Hours/Week) & Path Reveal
    S->>UI: Selects Goal (e.g., 5 hrs/week ≈ 43 min/day)
    UI->>API: Initialize Path & Save Goal
    API-->>UI: Path Generated (Units, Atoms, Estimated Hours)
    UI->>S: Reveal Summary & Immediate "Start First Lesson" CTA
```

### Onboarding Steps Detail

- **Step 1: Technical Interests & Preferences ($\le 4\text{ min}$):** 22 Likert-scale statements (8 interest, 4 work-style, 7 problem-type, 3 career-intent) evaluating cognitive preferences and technology affinities.
- **Step 2: Academic Background & Self-Placement ($\le 3\text{ min}$):** University year, completed SCU CS curriculum courses (pre-filling known foundational skills with course-provenance badges), and initial 0–5 ratings for core technologies.
- **Step 3: Optional Diagnostic Placement ($\le 5\text{ min}$):** Students can choose to prove prior competence across 2–3 claimed skills by answering focused diagnostic questions (pool $\ge 20$ items, capped at level 4 verified). Students who skip start at Level 0 without penalty.
- **Step 4: Career Match & Target Selection ($\le 2\text{ min}$):** Presents all 6 careers ranked by the AI recommendation service with match breakdown reason badges (`skill_fit`, `interest_fit`, `coverage`). The student commits to their target career and track.
- **Step 4 $\to$ Step 5 Transition (Readiness Summary Card):** Before proceeding to goal setting, the wizard renders a compact **Readiness Summary Card** displaying the student's initial verified baseline score, primary skill strengths, total identified gap count, and projected learning curve.
- **Step 5: Weekly Commitment & Path Reveal ($\le 1\text{ min}$):** Student selects their weekly study commitment in **hours per week** (1–20 hrs/week; presets: 2, 3, 5, or 10 hrs/week; default: 5 hrs/week, with an illustrative daily pacing indicator $\approx 43$ min/day). The screen reveals their personalized roadmap:
  > *"Your Path to Backend Developer: 7 Units · 412 Lessons · ~48 Hours of Practice. At 5 hours/week, you will reach market readiness by March 2027."*
- **Immediate First Action:** The summary card features a prominent "Start First Lesson" button. Tapping it drops the student straight into their first 3-minute lesson, satisfying NFR-04:
  - **First lesson started $\le 10\text{ min}$ unaided** (placement skipped).
  - **First lesson started $\le 15\text{ min}$** (placement completed).

---

## 6. Gamification and Engagement Rules

Gamification in Masar exists to support intrinsic motivation, consistent daily habit formation, and long-term memory retention.

### Experience Points (XP) Economy

XP reflects focused practice time and active cognitive effort. XP has no monetary value, cannot be traded, and is never deducted.

| Action | XP Awarded | Criteria / Rules |
|---|---|---|
| **Atom Lesson Completed (Base)** | +15 XP | Standard reward upon finishing all exercises in an atom. |
| **First-Pass Accuracy Bonus** | +5 XP | Awarded if lesson first-pass accuracy $\ge 80\%$ and all items are resolved (none missed 3 times). |
| **Spaced Review Completed** | +10 XP | Flat reward for completing a scheduled review card session in the Practice tab (no review accuracy bonus). |
| **Unit Checkpoint Passed** | +50 XP | Awarded for scoring $\ge 75\%$ (6/8 exercises) on an authoritative server-evaluated unit checkpoint. |
| **Stage Capstone Project Submitted** | +100 XP | Awarded upon submitting an accepted portfolio stage capstone project deliverable. |
| **Lesson Replay** | +2 XP | Flat practice reward for replaying already learned atoms (capped at 20 XP/day). |

### Weekly Goals, Streaks, and Timezones

1. **Study Goal Setting:** Students commit to a weekly study budget in **hours per week** (1–20 hrs/week; default: 5 hrs/week). The UI displays weekly progress alongside an illustrative daily pacing indicator ($\text{hours/week} \times 60 / 7 \approx \text{minutes/day}$, e.g. 5 hrs/week $\approx 43$ min/day).
2. **Streak Counter:** A streak increments when the student completes **any qualifying learning session** (at least one lesson, spaced review, or checkpoint that earns XP) during that calendar day. Hitting weekly study goal thresholds provides celebratory milestone XP and visual achievements, but daily streak continuity requires only a single completed practice activity.
3. **Timezone Authority:** All streak boundaries are evaluated against the student's configured IANA timezone (e.g., `Africa/Cairo`). Midnight in the student's local timezone defines the day cutoff, eliminating daylight savings bugs and server-time discrepancies.
4. **Streak Protections (Freezes):**
   - Students can equip up to **2 Streak Freezes** simultaneously.
   - Streak Freezes are earned naturally through 7-day streak milestones (never purchased with real money).
   - If a student misses a day, a Streak Freeze is consumed automatically, preserving the streak counter and notifying the student gently.
5. **Exam-Week Pause Flow:** Students can pause their streak for up to 14 consecutive calendar days per semester during official university examination periods (per FR-47). Pausing locks the streak without penalty and halts automated reminder emails.

### Copy Tone and Voice Guide

Masar communicates with students as a supportive, knowledgeable academic mentor.

| Scenario | ❌ Prohibited Dark-Pattern Copy | ✅ Approved Masar Copy |
|---|---|---|
| **Missed a Day** | *"You lost your streak! You made your mentor sad."* | *"Welcome back! Pick up where you left off with a quick 3-minute lesson."* |
| **Wrong Answer** | *"Wrong! You lost a life. 4 lives remaining."* | *"Not quite. Notice how the index order affects the composite lookup. Let's try it again."* |
| **Exam Alert** | *"Don't abandon your career! Practice now!"* | *"Midterms this week? You can pause your study streak in settings anytime."* |

---

## 7. Accessibility Architecture (WCAG 2.1 AA)

Masar's playful aesthetic is engineered strictly within the bounds of W3C Web Content Accessibility Guidelines (WCAG) 2.1 Level AA.

### Contrast and Color Discipline

- **Color Contrast Ratios:** All body text and code snippets maintain a minimum contrast ratio of **4.5:1** against backgrounds; large headers, icons, and active UI controls maintain at least **3.0:1** (SC 1.4.3, SC 1.4.11). In the brand Teal ramp, white on `brand-600` (`#0D9488`) is `3.74:1` (UI borders, icons, and active rings only), while white on `brand-700` (`#0F766E`) is `5.47:1` (primary button face) and `brand-800` (`#115E59`) is `7.58:1` (3D bottom lip and hover).
- **Dark Mode Legibility:** Dark canvas surfaces (`#0F172A`) match the mascot's `#0F172A` outline ink (`1.00:1`). All mascot renders include a solid `#E2E8F0` circular halo plate (`dark:bg-neutral-200` with `neutral-300` border, `14.48:1` ink contrast) in Dark mode so the character remains clearly legible.
- **Light Success Palette Contrast:** Standard bright gamified greens (`#00FF00`, `#22C55E`) fail contrast tests when paired with white text. Masar specifies high-contrast accessible variants (e.g., Forest Jade `#15803D` on white, or deep slate text `#0F172A` on mint background `#86EFAC`).
- **No Color-Only Signaling (SC 1.4.1):** Every status, validation state, and difficulty level combines color with text labels, icons, or geometric patterns.

### Motion, Vestibular Safety, and Audio

- **Vestibular Safety (SC 2.3.1 & SC 2.3.3):** Celebratory confetti, winding path transitions, and bouncy level-up animations are fully disabled when the user has enabled the operating system's `prefers-reduced-motion` setting. Reduced motion mode replaces motion with smooth instant fades.
- **Flashing Thresholds (SC 2.3.1):** No screen element, progress bar, or celebration effect flashes or strobes faster than 3 times per second.
- **Audio Defaults:** Sound effects (chimes, clicks) are **muted by default**. Audio can be enabled optionally in preferences and is never used as the sole indicator of an event.

### Keyboard and Screen Reader Support

- **Keyboard Traversal:** The entire Lesson Player is 100% keyboard-navigable without requiring a pointing device. Navigation between options and buttons is handled via `Tab` and `Shift+Tab`; selection and submission use `Enter` or `Space` (character keys `1`–`9` are omitted per WCAG 2.1 SC 2.1.4); `Alt+ArrowUp`/`Alt+ArrowDown` reorder Parsons/token lines and `ArrowUp`/`ArrowDown` navigate Spot-the-Defect code lines.
- **Bilingual & RTL Support:** Masar's layout supports bidirectional rendering. In Arabic mode, navigation and prose flow Right-to-Left (RTL), while code blocks, SQL queries, and terminal commands remain isolated Left-to-Right (LTR) islands.
- **Accessible Chart Equivalents:** All graphical career gap charts and readiness progress wheels provide direct tabular or textual equivalents for screen reader users.

---

## 8. State Handling: Empty, Loading, and Error States

Robust user experience requires graceful, helpful interface states across unreliable network conditions.

1. **Backend Cold Starts:** When waking up sleeping free-tier backend services, the UI displays a branded animated pulse with transparent copy:
   > *"Waking up Masar services... This takes about 20 seconds on our free-tier hosting. Your lesson content is already loaded!"*
2. **Network Disconnection / Offline Mode:** If network connectivity drops during a lesson, the Lesson Player continues uninterrupted using the pre-cached static unit bundle. An unobtrusive banner indicates: *"Offline: answers will sync when connection is restored."* Attempt submissions are queued in `localStorage` and dispatched automatically upon reconnection.
3. **No Due Reviews (Zero State):** When a student opens the Practice tab with zero pending reviews, the UI displays a cheerful illustration:
   > *"All caught up! Your memory banks are fully charged. Return tomorrow or practice ahead on your active Path."*
4. **Content-Limited Career Warning:** If a student selects a career track with partial content coverage (e.g., Tier 2 or 3 tracks during early rollout), a banner explains:
   > *"Foundations and Core units are fully active. Advanced specialization lessons for this career are currently being reviewed by faculty."*

---

## 9. Privacy-Preserving Telemetry

To support empirical evaluation of Masar's educational effectiveness ([RQ7 & RQ8](09-evaluation.md#rq7)), the platform captures anonymized, privacy-minimal learning telemetry.

### Telemetry Events Captured

- `lesson_started`: `{ atom_id, timestamp, entry_point }`
- `exercise_evaluated`: `{ exercise_id, attempt_number, duration_ms, is_correct, mistake_type }`
- `lesson_completed`: `{ atom_id, total_duration_seconds, score_percent, xp_awarded }`
- `review_card_answered`: `{ atom_id, leitner_box_from, leitner_box_to, latency_ms }`

### Privacy Constraints

- **Zero Free-Text Capture:** Telemetry streams never capture student chat messages, free-form notes, or personally identifiable information.
- **Aggregated Analytics:** Student logs are analyzed in aggregate for psychometric item analysis (identifying ambiguous exercises or unexpected failure spikes).
- **Advisor Suppression:** Advisor cohort dashboards suppress analytics for any atom or unit with fewer than 5 student attempts ($k \ge 5$) to prevent deanonymization.

---

## 10. Design-System Deliverables for Yousef Khaled

To support frontend implementation in Slice 3 and Slice 4, the following design assets and specifications are assigned to lead designer Yousef Khaled:

1. **Token System (Tailwind CSS):**
   - **Palette (Locked, Light & Dark modes):** Primary Brand **Teal** (`brand-600` `#0D9488` for UI/icons/borders only at `3.74:1`, `brand-700` `#0F766E` for white-text primary buttons at `5.47:1`, `brand-800` `#115E59` for tactile 3D lips/hover at `7.58:1`), Accent **Blue** (`#2563EB` / `accent-600` for charts, info indicators, XP, and checkpoint hexagons), Surface neutrals (Slate `#0F172A` to `#F8FAFC`), and WCAG-compliant semantic tokens (Success Forest `#15803D`, Error Crimson `#B91C1C` / `error-700`, Warning Amber `#D97706`). *Navy and Gold brand accents are explicitly retired per the locked Design System.*
   - **Typography (Locked):** **Thmanyah Sans** as the primary production typeface for Arabic and English UI copy, headings, and labels, with **Cairo** as the CSS/Figma cloud fallback (since `Thmanyah Sans` is self-hosted and unavailable in Figma cloud fonts). Monospace pairing for `dir="ltr"` code blocks and terminal outputs (`JetBrains Mono` or `Fira Code`).
2. **Component Library:**
   - `PathNode`: Vector/button component rendering all 6 `AtomDisplayState` values with distinct icons, borders, tactile 3D lips, and ARIA labels (`aria-disabled="true"` on `locked`).
   - `MilestoneNode`: Inline SVG polygons (never `clip-path`, so strokes stay crisp) for Unit Checkpoint hexagons and Stage Capstone diamonds.
   - `UnitBanner`: Airy unit header with a single `Guidebook` button and 3D bottom lip.
   - `TactileTile`: 3D bevel exercise option/pair/token tile with no `1`–`9` shortcut badges (`WCAG 2.1.4`).
   - `ThemeToggle`: Light/Dark switcher controlling Tailwind `dark` class and `masar-theme` storage key.
   - `Mascot`: Renders the 5 OD-3 SVGs with a dark-mode translucent circular halo plate.
   - `ExerciseContainer`: Polymorphic container hosting Multiple Choice, Parsons reordering, Blank-Fill, and Spot-the-Defect inputs.
   - `ResultSheet`: Animated, accessible bottom sheet using `success` and `error-700` design tokens.
   - `StreakFlameWidget`: Animated streak counter with freeze shield indicators.
   - `ReadinessRing`: Circular SVG progress indicator displaying continuous readiness $c(s)$.
3. **Bespoke Mascot & Illustrations Plan:**
   - 5 initial SVG states for Masar's original mascot (Slice 1/2 readiness, `< 30 KB` each, `Teal #0D9488 + Amber #D97706 + Slate-900 #0F172A` ink, wrapped in a subtle circular halo plate on dark surfaces): `normal`, `celebration`, `empty-state`, `encouragement`, and `cold-start-loading` (plus `welcoming` draft for Slice 5 and `thinking` draft for Slice 7).
   - *Status Note:* On `2026-12-20`, the design system restarted from zero in the unified Figma file [`Masar — Design System & App`](https://www.figma.com/design/bZR0ottiWZt555CPIq8by3) (folder `706016666`), adding Light and Dark variable modes and tactile 3D button/tile styling while keeping the locked Teal / Blue / Slate palette ([OD-3](15-open-decisions.md#od-3)). Prior PR `#78` was closed; Frontend implementation continues under [`#76`](https://github.com/Masar-SCU/Masar/issues/76).

---

**Next:** [14 — Content Authoring Pipeline](14-content-pipeline.md)
