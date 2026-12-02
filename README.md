# StudyForge

AI-assisted study, quiz, and practice platform.

StudyForge helps learners organize private study materials, create practice questions, take tests, track results, and review questions with spaced-repetition flashcards.

## Implementation snapshot

- [x] Days 1–3 — Requirements, design diagrams, and solution scaffold.
- [x] Day 4 — Identity registration/login, JWT access tokens, rotating refresh tokens, and role authorization.
- [x] Day 5 — Subject and study-material CRUD with owner-scoped access.
- [x] Day 6 — Question-set model, four question types, and server-side validation.
- [x] Day 7 — Persistence/API integration and scoring unit tests added; EF migration and local verification remain pending.
- [x] Day 8 — Test attempts, server-side scoring, persisted answers, and result API.
- [x] Day 9 — AI question generation with strict JSON Schema validation and an unavailable-provider fallback.
- [x] Days 10–12 — Multiple question types, flashcard scheduling/review API, and learner dashboard statistics API.
- [x] Initial learner UI — Responsive landing/authentication, clickable subject workspace, study-material CRUD, manual question creation, AI generation entry point, test player, results, progress dashboard, and flashcard review.

The manual question-set form currently creates one question per set. The API data model and validation support larger sets and all four question types; expanding the browser builder to author multiple questions in one set is still part of the remaining UI work.

## Verification status

GitHub Actions runs the solution restore, Release build, and automated test suite on pushes to `main`. A successful CI run does not replace local EF migration, API/database runtime, browser workflow, security, or accessibility verification.

Before running locally, generate and apply the SQLite EF Core migration described in [docs/SETUP.md](docs/SETUP.md). AI generation also requires a compatible provider endpoint/model configured through User Secrets or environment variables. Manual question sets and test-taking do not require an AI provider.

## Architecture

StudyForge.Web → HTTPS/JSON → StudyForge.API → Application services/contracts → Domain → Infrastructure / EF Core / SQLite.

The web frontend uses a server-side session to hold API access and refresh tokens; tokens are not written into browser local storage. The browser never receives AI provider credentials or JWT signing secrets.

## Technology

- .NET 10 / ASP.NET Core
- SQLite and Entity Framework Core
- ASP.NET Core Identity and JWT bearer authentication
- Swagger / OpenAPI
- Bootstrap 5, HTML, CSS, and JavaScript

## Documentation

- [Local setup](docs/SETUP.md)
- [Authentication](docs/DAY-4-AUTHENTICATION.md)
- [Days 5–9 implementation notes](docs/DAY-5-TO-9.md)
- [Testing checklist](docs/TESTING.md)
- [21-day project plan](docs/PROJECT_PLAN.md)
