# Meal-scheme business requirements

Dec 20, 2026 · @Vasyl Merynher

## Overview

Meal-scheme is a shared weekly meal planner for a small household. It replaces ad-hoc phone notes with a calendar-style week where each meal slot holds ready dishes, a side with a protein, or eating out. It remembers everything the household has planned before, so good meals stop being forgotten.

**Problem.** Every day the household asks “what do we eat for lunch and dinner?” without a written plan. Decisions are chaotic, food in the freezer gets forgotten, and dishes cooked a month ago drop out of memory. Phone notes were tried, but keeping them up to date by hand is tedious and they don’t surface past meals.

**Vision.** Once a week, the user checks what food they have at home and plans the coming week in meal-scheme. They pick meals from a growing library of dishes, sides, proteins and places they’ve already used, or add new ones in place. Both partners see and edit the same plan from desktop or phone.

**Product stance.** The MVP serves one real household of two people. It is also a learning project in end-to-end delivery, so engineering quality (tests, error handling, CI/CD, infrastructure as code, security) is a first-class requirement. The design leaves room for real users later without building for them now.

## Goals, non-goals and success criteria

The MVP succeeds when both partners plan every week in meal-scheme for one month without going back to phone notes.

**Goals**

1. Give a two-person household one shared, structured weekly meal plan.
2. Make every previously used dish, side, protein and place instantly reusable, so good meals are not forgotten.
3. Work comfortably on desktop and on a phone browser.
4. Be secure by default: only signed-in household members can see or change household data.
5. Ship the smallest usable product on a production-grade foundation: automated tests, structured error handling, CI/CD pipelines and infrastructure as code.
6. Keep the design open for the backlog items in this document without building them now.

**Non-goals for the MVP**

- Raw ingredients or product inventory (eggs, potatoes, freezer stock). The library holds only ready dishes and cooked components.
- Recipes, ingredient lists, photos, nutrition or calorie tracking.
- Shopping lists.
- Notifications or reminders.
- Real-time collaboration. Last save wins.
- Scaling for many households, billing, public sign-up marketing or an admin panel.
- Languages other than English.
- Native mobile apps.

**Success criteria**

| Criterion | Target |
| --- | --- |
| Weekly use | Both partners plan 4 consecutive weeks in meal-scheme |
| Replaces notes | No meal planning happens in phone notes during those 4 weeks |
| Reuse | Most planned entries come from the existing library rather than being typed new |
| Reliability | No data loss and no unauthorized access; errors are logged and visible |
| Delivery | Every change to main is built, tested and deployed through the pipeline |

## Users, roles and permissions

There are two roles per household, Owner and Member. A person can hold different roles in different households.

- **Visitor**: not signed in. Sees only the sign-in page.
- **User**: signed in with Google. Can create households and sees only the households they belong to.
- **Owner**: the user who created the household. Plans meals and manages members.
- **Member**: a user added by the owner. Plans meals only.

| Capability | Owner | Member |
| --- | --- | --- |
| View the household plan, library and history | Yes | Yes |
| Add, edit or remove meal entries and day notes in current and future weeks | Yes | Yes |
| Add and edit library items (dishes, sides, proteins, places) | Yes | Yes |
| Add a member by email | Yes | No |
| Rename the household | Yes | No |

Household management stays minimal in the MVP. Removing members, leaving a household, transferring ownership and deleting a household are in the backlog.

## Glossary and domain model

All planning data belongs to a household. A user reaches it only through membership.

| Term | Meaning | Key attributes |
| --- | --- | --- |
| User | A person signed in with Google | Google subject id, email, display name |
| Household | A group that shares one plan and one library | Name, owner |
| Membership | Links a user to a household with a role | User, household, role (Owner or Member) |
| Pending member | An email the owner added before that person ever signed in | Email, household, added by |
| Week | Monday to Sunday, identified by its Monday date | Start date |
| Day | One calendar date in the household’s plan | Date, note |
| Meal slot | A fixed meal time in a day: Breakfast, Lunch, Dinner | Slot type, order |
| Meal entry | One thing eaten in a slot. A slot holds zero or more entries | Type, references, name snapshot, order |
| Dish | A ready meal eaten as is, e.g. Lasagna, Borscht | Name |
| Side | A cooked base component, e.g. Pasta, Mashed potatoes, Rice | Name |
| Protein | A cooked protein component, e.g. Sausages, Chicken, Steak | Name |
| Place | A restaurant or cafe, e.g. Puzata Hata | Name |
| Library | The household’s dishes, sides, proteins and places | Items of the four kinds |
| Day note | One shared plain-text note per day, e.g. “Take the meat out of the freezer” | Text, up to 1,000 characters |

**Meal entry types**

1. **Dish entry**: exactly one dish.
2. **Combo entry**: exactly one side plus exactly one protein. Both are required.
3. **Eating-out entry**: optionally one place. With no place it shows as “Eating out”.

**History snapshot.** Each meal entry stores the display names of the items it uses at the moment it is saved, alongside the item references. Renaming a library item changes only future selections. Past and already-planned entries keep their stored names.

## Functional requirements

Each requirement has an id for traceability in tickets, tests and commits. All are MVP unless marked otherwise.

### Authentication (AUTH)

- **AUTH-1 Google sign-in.** Users sign in only with Google. There are no local passwords.
  - Given a visitor, when they open any app page, then they are sent to the sign-in page.
  - Given a first-time Google sign-in, then a user record is created from the Google profile.
- **AUTH-2 Sign out.** A signed-in user can sign out from any page, which ends their session.
- **AUTH-3 Session expiry.** An expired session sends the user back to sign-in without losing the page they wanted.

### Households (HH)

- **HH-1 Create household.** A user can create a household by giving it a name. The creator becomes its Owner.
  - Given a new user with no households, when they sign in, then they are asked to create one, or they see households they were added to.
- **HH-2 Switch household.** A user in several households can switch between them. The app remembers the last one used.
- **HH-3 Add member by email.** The owner adds a member by entering an email address.
  - Given the email belongs to an existing user, then they become a Member immediately.
  - Given no user has that email yet, then a pending member is stored and turned into a membership the first time that person signs in with a Google account with that email.
  - Given the email is already a member or pending, then the app says so and changes nothing.
  - No email is sent. The owner tells the person themselves.
- **HH-4 View members.** Owner and members see the list of members and pending members.
- **HH-5 Rename household.** Only the owner can rename the household.

### Weekly plan (PLAN)

- **PLAN-1 Week view.** The plan shows one week, Monday to Sunday. Each day shows Breakfast, Lunch and Dinner slots, their entries and the day note.
- **PLAN-2 Default week.** The plan opens on the current week, with today highlighted.
- **PLAN-3 Navigate weeks.** The user can move to the previous or next week and jump back to the current week.
- **PLAN-4 Editable range.** The current week and all future weeks are editable. Weeks that ended before the current week are read-only.
  - Given a past week, then add, edit, delete and note controls are hidden and the API rejects changes.
- **PLAN-5 Empty slots.** A slot may stay empty. Empty slots show a clear “add” action in editable weeks.

### Meal entries (ENTRY)

- **ENTRY-1 Add entry.** In an editable slot the user chooses an entry type: Dish, Side + Protein, or Eating out.
- **ENTRY-2 Pick from library.** Each item field is a searchable dropdown of the household’s items of that kind, sorted A to Z.
  - Given the user types, then the list filters by case-insensitive substring match.
  - Given lasagna and soup were planned in an earlier week, then they appear in the Dish dropdown in any later week.
- **ENTRY-3 Add new item inline.** If no item matches, the user can create it from the dropdown (“Add ‘Pilaf’ as a new dish”). It is saved to the library and selected.
- **ENTRY-4 Side + Protein.** A combo entry needs both a side and a protein before it can be saved.
- **ENTRY-5 Eating out.** The place is optional. The user can pick a saved place or add a new one inline.
- **ENTRY-6 Several entries per slot.** A slot can hold several entries of any types, e.g. Lasagna and Rice + Chicken at the same dinner. Entries are not assigned to a person.
- **ENTRY-7 Edit and remove.** The user can change or delete any entry in an editable week.
- **ENTRY-8 Repeat freely.** The same item can be used in any number of slots and days. There is no automatic leftover logic.

### Library (LIB)

- **LIB-1 Shared library.** Dishes, sides, proteins and places are shared by everyone in the household and isolated from other households.
- **LIB-2 Browse library.** A library page lists each kind A to Z with search.
- **LIB-3 Add item.** Users can add items from the library page as well as inline (ENTRY-3).
- **LIB-4 Rename item.** Users can rename an item. Existing meal entries keep their stored names. Only new selections use the new name.
- **LIB-5 Archive item.** Users can archive an item. Archived items are hidden from dropdowns and kept in history. Archived items can be restored from the library page. Items are never hard-deleted in the MVP.

### Day notes (NOTE)

- **NOTE-1 Day note.** Each day in an editable week has one shared plain-text note of up to 1,000 characters.
- **NOTE-2 Visible on the day.** The note shows within its day in the week view. Past notes are read-only.

### History (HIST)

- **HIST-1 Browse history.** Users can go back to any past week and see its entries and notes exactly as saved.

### Later, not in the first release

- **COPY-1 Copy a day.** Copy all entries of one day to another editable day. Entries in the target day are kept, and copied ones are added. Planned as the first post-MVP feature.

## Business rules

These rules are enforced by the API, not only the UI, and each needs automated tests.

| Id | Rule |
| --- | --- |
| BR-1 | Every planning and library record belongs to exactly one household. A user can read or change it only if they are a member of that household. |
| BR-2 | Only the household owner can add members or rename the household. |
| BR-3 | Names are trimmed, inner whitespace is collapsed to single spaces, and the first character is upper-cased. The rest is kept as typed. “  lasagna “ becomes “Lasagna”. Non-Latin scripts are supported, e.g. "борщ" becomes "Борщ". |
| BR-4 | Item names are 1 to 100 characters after normalization. Place names follow the same rule. |
| BR-5 | Dish, side and protein names are unique together within a household, compared case-insensitively. “Pasta” can’t be both a side and a dish, and “Rice” can’t be both a side and a protein. |
| BR-6 | Place names are unique among places within a household, compared case-insensitively. A place may share a name with a dish. |
| BR-7 | Uniqueness also counts archived items. Adding a name that matches an archived item offers to restore it instead. |
| BR-8 | A combo entry has exactly one side and exactly one protein. A dish entry has exactly one dish. An eating-out entry has zero or one place. |
| BR-9 | A slot holds zero or more entries, kept in the order they were added. |
| BR-10 | Weeks run Monday to Sunday. A week is past when its Sunday is before today. Past weeks are read-only. |
| BR-11 | “Today” is calculated in the user’s browser time zone. The API stores dates as calendar dates with no time zone. |
| BR-12 | A meal entry stores a snapshot of the item names at save time. Renaming or archiving an item never changes existing entries. |
| BR-13 | Concurrent edits use last save wins. Data is reloaded when the user opens or refreshes a week. |
| BR-14 | A day note is plain text of up to 1,000 characters. An empty note is the same as no note. |
| BR-15 | A pending member is matched to a new sign-in by email, compared case-insensitively, and only when Google reports the email as verified. |

## UX requirements

The app is a responsive web app with two layouts for one week view, and it is usable one-handed on a phone.

- **UX-1 Desktop layout.** A 7-column grid like Google Calendar’s week view, with days as columns and Breakfast, Lunch and Dinner as rows. The day note sits at the top or bottom of each column.
- **UX-2 Mobile layout.** Below a tablet breakpoint, the week is one tall vertical list of days, Monday to Sunday. On opening the current week, the list scrolls to today automatically.
- **UX-3 Entry display.** Entries read naturally: “Lasagna”, “Rice + Chicken”, “Eating out: Puzata Hata”, “Eating out”. Each type has a small distinct icon or label.
- **UX-4 Fast entry.** Adding an entry takes at most: pick a type, type a few letters, select or create. The dropdown is keyboard-friendly on desktop and touch-friendly on mobile.
- **UX-5 Today and past.** Today is highlighted. Past weeks look visibly read-only.
- **UX-6 Household context.** The current household name is always visible, with a switcher when the user has more than one.
- **UX-7 Feedback.** Saves show success or a clear, human-readable error. Validation messages explain the rule, e.g. “‘Pasta’ already exists as a side.”
- **UX-8 Loading and empty states.** Each view has loading, empty and error states. A new household shows a short hint on how to plan the first week.
- **UX-9 Accessibility.** Follow WCAG 2.1 AA basics: keyboard navigation, visible focus, labelled controls and sufficient contrast.
- **UX-10 Language.** English only, but all UI strings live in one place so localization can be added later.

## Non-functional and engineering requirements

Engineering process is part of the product. The MVP is not done until tests, pipelines and infrastructure are in place, even with a small feature set.

### Technology and hosting

| Area | Choice |
| --- | --- |
| Backend | ASP.NET Core Web API on the current .NET LTS release, C# |
| Frontend | Single-page app in React, built with Vite, TypeScript |
| Database | PostgreSQL on Neon, accessed with EF Core and versioned migrations |
| API hosting | Azure Container Apps on the Consumption plan, scaling to zero when idle |
| Frontend hosting | Static hosting, e.g. Azure Static Web Apps |
| Identity | Google as the only identity provider (OpenID Connect) |
| Source and CI/CD | Git repository with automated pipelines, e.g. GitHub Actions |

**Cost.** Staying on free or lowest-cost tiers is a hard constraint. Scale-to-zero and a short cold start on first request are acceptable.

### Security

- **SEC-1** Every API endpoint except health checks requires authentication. Phase 1 has one temporary exception: an anonymous GET /api/hello that reads no household data, used by the walking-skeleton hello page. It is deleted in phase 2.
- **SEC-2** Authorization checks household membership and role on every request, server side (BR-1, BR-2). One household’s data is never returned to another household’s members. This needs dedicated tests.
- **SEC-3** Google tokens are validated properly (issuer, audience, signature, expiry). Session tokens or cookies are short-lived. Prefer HttpOnly, Secure, SameSite cookies over storing tokens in browser storage.
- **SEC-4** HTTPS only, with HSTS. CORS allows only the app’s own frontend origin.
- **SEC-5** No secrets in source control. Secrets live in Azure Key Vault or the platform’s secret store and are injected at deploy time.
- **SEC-6** All input is validated server side. Queries are parameterized through the ORM. Output is encoded by the frontend framework.
- **SEC-7** Security headers are set (Content-Security-Policy, X-Content-Type-Options, Referrer-Policy, frame protection).
- **SEC-8** Basic rate limiting on the API to limit abuse.
- **SEC-9** Dependencies are scanned automatically in CI, and known high or critical issues block the merge.
- **SEC-10** Logs never contain tokens or full personal data beyond the user id.

### Architecture and code quality

- **ARC-1** The backend has clear layers (API, application, domain, infrastructure). Business rules live in the domain or application layer, not in controllers or the UI.
- **ARC-2** Errors are handled centrally. The API returns RFC 9457 Problem Details with a correlation id. Validation errors list each field and its message.
- **ARC-3** The API is documented with OpenAPI. The frontend’s API client may be generated from it.
- **ARC-4** Every table is scoped by household, so features like more households, more meal slots and admin tooling fit without redesign.
- **ARC-5** Meal slot types come from data or configuration, not hard-coded across the code, so extra slots (e.g. a second lunch or snacks) can be added later.
- **ARC-6** Library items are modelled so photos, ingredients text, recipe text and a favorite flag can be added later without migrating existing entries.
- **ARC-7** Linting and formatting are enforced in CI for both backend and frontend.

### Testing

- **TEST-1** Unit tests cover domain rules, especially every BR rule.
- **TEST-2** Integration tests are out of scope for now. When they are added, they run the API against a real PostgreSQL instance (e.g. Testcontainers), covering auth, household isolation and each endpoint’s happy and failure paths.
- **TEST-3** Frontend unit tests cover components with logic, such as the entry form and week navigation.
- **TEST-4** Automated end-to-end and browser tests (e.g. Playwright) are out of scope. Key flows such as sign-in, planning an entry with an inline new item, and viewing a past week are checked manually before release.
- **TEST-5** All tests run in CI on every pull request and must pass before merge.

### Delivery and operations

- **OPS-1** All Azure resources are defined as infrastructure as code with Terraform. Nothing is created by hand in the portal except one-time bootstrap.
- **OPS-2** The API is packaged as a Docker image. A Docker Compose setup runs the whole system locally (API, frontend and PostgreSQL) for local system testing and development.
- **OPS-3** Pipelines: on pull request, build, lint, test and scan. On merge to main, build images, apply migrations and deploy to production. There is a single production environment, with no staging environment in the MVP.
- **OPS-4** Database migrations are versioned, run automatically during deploy and are backward compatible with the running version.
- **OPS-5** Structured logs, request tracing and error tracking go to Azure Application Insights or a free-tier equivalent.
- **OPS-6** A health check endpoint is used by the hosting platform.
- **OPS-7** Neon’s built-in backups or point-in-time restore cover data recovery.

### Performance and availability

- **PERF-1** With a warm instance, loading a week returns in under 500 ms at the API and renders in under 2 seconds on a mid-range phone over 4G.
- **PERF-2** Loading a week is one API call that returns its days, entries and notes, not one call per slot.
- **AVL-1** Best-effort availability with no formal SLA. Cold starts after idle time are acceptable.

## MVP scope and backlog

The MVP is sign-in, one shared household, the week planner with three slots, the shared library and read-only history. Everything else waits.

| Feature | Release | Note |
| --- | --- | --- |
| Google sign-in and sign-out | MVP | AUTH-1 to AUTH-3 |
| Create and switch households | MVP | HH-1, HH-2 |
| Add member by email (pending until first sign-in) | MVP | HH-3 |
| Week view, desktop grid and mobile list with auto-scroll to today | MVP | PLAN-1 to PLAN-5, UX-1, UX-2 |
| Dish, Side + Protein and Eating-out entries, several per slot | MVP | ENTRY-1 to ENTRY-8 |
| Shared library with inline add, rename and archive | MVP | LIB-1 to LIB-5 |
| Daily shared note | MVP | NOTE-1, NOTE-2 |
| Read-only past weeks | MVP | HIST-1 |
| Tests, CI/CD, IaC, logging, security baseline | MVP | All NFR sections |
| Copy a whole day to another day | Next | COPY-1 |
| Favorite items and sorting by favorites | Later |  |
| Photo, ingredients text and recipe text per dish | Later |  |
| Extra or custom meal slots (e.g. second lunch, snacks) | Later | Enabled by ARC-5 |
| Invite links | Later | Replaces or complements email add |
| Remove member, leave household, transfer ownership, delete household | Later |  |
| Notifications and reminders (e.g. from day notes) | Later |  |
| Editing past weeks | Later | Only if real use shows a need |
| Account deletion and an admin panel | Later | Needed before opening to public users |
| Real-time sync between partners | Later | Only if last save wins causes problems |
| Localization (e.g. Ukrainian) | Later | Enabled by UX-10 |

## Assumptions and open questions

The assumptions below fill gaps in the discovery rounds. Change any that are wrong before the build starts.

**Assumptions**

| Id | Assumption |
| --- | --- |
| A-1 | The three slots are Breakfast, Lunch and Dinner (the midday and evening meals discussed as “dinner” and “supper”). |
| A-2 | Name uniqueness applies across dishes, sides and proteins together, not only between sides and dishes. |
| A-3 | Renaming an item doesn’t change entries already planned for future days. Only new selections use the new name. |
| A-4 | Library items are archived rather than deleted, so history is never broken. |
| A-5 | The whole current week stays editable, including days earlier in the week. Only earlier weeks are read-only. |
| A-6 | Members can add, rename and archive library items, not only the owner. |
| A-7 | Adding a member sends no email. The owner tells the person to sign in. |
| A-8 | The household owner can’t be removed and ownership can’t change in the MVP. |

**Open technical decisions for the engineer**

- [ ] Auth flow: backend-issued HttpOnly cookie (backend-for-frontend) or bearer tokens. This depends on whether frontend and API share a domain.

**Decided technical choices**

| Area | Decision |
| --- | --- |
| Infrastructure as code | Terraform |
| Environments | Production only for the MVP |
| Local system testing | Docker Compose runs API, frontend and PostgreSQL together |
| Domain | mealscheme.com, registered with Cloudflare Registrar and using Cloudflare DNS. Records pointing to Azure are DNS only (not proxied) so Azure can issue managed certificates. A shared domain (e.g. app and api subdomains) makes a cookie-based auth flow straightforward. |
| API hosting | Azure Container Apps on the Consumption plan, scaling to zero when idle. Reasons are in docs/adr/0001-api-hosting.md. |
| Image registry | GitHub Container Registry with public images. Reasons are in docs/adr/0002-image-registry.md. |
| Frontend stack | React with Vite, Base UI components and CSS Modules. Reasons are in docs/adr/0003-frontend-stack.md. |

## Delivery phases for an AI-assisted build

Build in five thin phases. Each phase ends deployed to Azure through the pipeline and reviewed by the engineer before the next starts.

1. **Walking skeleton.** Repository structure, backend and frontend projects, Docker image, Docker Compose for running the system locally, Terraform for all Azure resources, Neon database, CI/CD pipelines, health check, logging and a “hello” page deployed end to end. Requirements: OPS-1 to OPS-6, ARC-2, ARC-3, ARC-7, SEC-4, SEC-5, SEC-7, SEC-9.
2. **Identity and households.** Google sign-in, user records, create and switch households, add member by email with pending members, and authorization on every endpoint. Requirements: AUTH, HH, SEC-1 to SEC-3, BR-1, BR-2, BR-15.
3. **Library.** Dishes, sides, proteins and places with name normalization, uniqueness, rename and archive. Requirements: LIB, BR-3 to BR-7.
4. **Week planner.** Week view on desktop and mobile, meal entries of all three types with inline item creation, day notes, week navigation and read-only past weeks. Requirements: PLAN, ENTRY, NOTE, HIST, UX, BR-8 to BR-14, PERF.
5. **Hardening and launch.** Manual check of key flows, accessibility pass, rate limiting, error and empty states, then real use by the household for the four-week success period. Requirements: TEST-4, SEC-8, UX-7 to UX-9.

**Definition of done for every task**

- [ ] Linked to requirement ids from this document
- [ ] Unit tests written and passing in CI (integration tests are out of scope for now, TEST-2)
- [ ] Business rules enforced in the API, not only in the UI
- [ ] Errors returned as Problem Details and logged with a correlation id
- [ ] No secrets committed. Infrastructure changes are made in IaC.
- [ ] Deployed through the pipeline and checked on desktop and phone
- [ ] Reviewed and approved by the engineer

**Instructions for the AI agent.** Treat this document as the source of truth. Don’t build backlog items. Respect the extension points in ARC-4 to ARC-6. If a requirement is ambiguous, stop and ask rather than guess, and record the answer here.
