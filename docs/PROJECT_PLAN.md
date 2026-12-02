# StudyForge implementation plan

## Source of truth
This plan follows the StudyForge project proposal. A task is marked implemented only when its artifacts exist, and tested only after its checks have actually run.

## 21-day roadmap
1. Freeze requirements, roles, acceptance criteria, and MVP scope.
2. Design use-case, activity, sequence, and ERD diagrams.
3. Create API/Web/Domain/Application/Infrastructure/Tests projects; configure SQLite, EF Core, and Swagger.
4. Implement registration, login, JWT, refresh tokens, and role policies.
5. Build subjects, study-material CRUD, and ownership rules.
6. Build question-set/question models and validation.
7. Week 1 integration gate: API workflows, migrations, and automated tests.
8. Implement test engine, scoring, and answer persistence.
9. Integrate AI question generation with strict JSON schema and fallback.
10. Implement multiple choice, true/false, fill-in and short-answer flows.
11. Implement flashcards, review state and mistake review.
12. Build dashboard, progress statistics and test history.
13. Add SignalR/live updates and notifications if required.
14. Week 2 integration gate: generation → test → score → review workflow.
15. Build responsive landing, login and study-material screens.
16. Build test builder, test player and question navigation.
17. Build results, flashcards, progress and admin screens.
18. Security, API, unit/integration and edge-case testing.
19. Usability, accessibility, mobile layout and performance pass.
20. Complete documentation, screenshots, ERD/UML, test evidence and installation guide.
21. Final demo and package source code, database/scripts, PDF, tests, and presentation.

## Milestone status
- Day 1 — Requirements and MVP scope documented in `docs/requirements/MVP_SCOPE.md`.
- Day 2 — Design diagrams documented in `docs/diagrams/`.
- Day 3 — Solution scaffold and infrastructure configuration committed.
- Day 4 — Identity registration/login, JWT, refresh-token rotation, role seeding and role policies implemented. See `docs/DAY-4-AUTHENTICATION.md`.
- Day 5 — Subject and study-material CRUD with owner-scoped API queries implemented.
- Day 6 — Question-set models, four question types and server-side validation implemented; web UI now includes a manual multiple-choice set creator.
- Day 7 — Persistence/API integration and scoring unit tests added; EF migration and local database verification remain pending.
- Day 8 — Test attempts, answer persistence, server-side scoring and result API implemented; MVC test player and result review screens added.
- Day 9 — Strict JSON Schema AI question generation and unavailable-AI fallback implemented; study-material cards now expose AI practice generation.
- Day 10 — API and manual MVC creator support multiple-choice, true/false, fill-in-blank and short-answer questions; AI generation can create multi-question sets.
- Day 11 — Spaced-repetition API and flashcard review screen wired together. Flashcard review persistence is now registered in the EF Core model; a migration must be generated/applied locally.
- Day 12 — Dashboard API and MVC progress summary/recent-test screen implemented.
- Day 16–17 — MVC practice-set creator, multi-question test player, results, flashcard and dashboard screens implemented. Advanced question navigation and richer admin management remain to be completed; an aggregate admin overview is now available.
- Verification — GitHub Actions build/test is running for the latest commits. Local migration, endpoint, browser, security and accessibility verification are still outstanding; see `docs/TESTING.md`.

## MVP priorities
The first usable release prioritizes account access, private study subjects/material, practice question creation/generation, answering and scoring tests, reviewing mistakes, and flashcards. Teacher/class features, SignalR/live notifications, and advanced analytics remain optional extensions unless later requirements make them mandatory.
