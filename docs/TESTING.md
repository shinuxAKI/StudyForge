# StudyForge verification checklist

This file records checks to execute against a local .NET 10 environment. Do not mark a test as passed until it has actually been run and its result recorded.

## Build checks
- [ ] `dotnet restore StudyForge.sln`
- [ ] `dotnet build StudyForge.sln --no-restore --configuration Release`
- [ ] `dotnet test StudyForge.sln --no-build --configuration Release`

## Day 4 authentication checks
1. Configure the JWT signing key using User Secrets.
2. Generate and apply the Identity/refresh-token EF Core migration.
3. Start the API and open Swagger.
4. Register a student; expect HTTP 201 and the Student role.
5. Register the same email again; expect HTTP 400.
6. Log in with a correct password; expect HTTP 200.
7. Log in with an incorrect password; expect HTTP 401.
8. Use a Student access token on `GET /api/admin/access`; expect HTTP 403.
9. Refresh a valid refresh token; expect HTTP 200 and a replacement token.
10. Attempt to refresh with the old token; expect HTTP 401.
11. Log out with the replacement refresh token; expect HTTP 204.
12. Attempt to refresh with the logged-out token; expect HTTP 401.

## Study workflow checks
After applying the latest SQLite migration and starting the API and MVC app:

1. Register and log in; verify the workspace loads.
2. Confirm the session stores token expirations, then wait until the 15-minute access token expires; make another workspace request and verify the refresh token rotates and the session remains active.
3. Create a subject, open its clickable tile, add notes, read them, edit the subject, and delete a material.
4. Create a manual set with multiple questions using multiple-choice, true/false, fill-in-the-blank and short-answer types; verify each choice question has exactly one correct option.
5. Open Practice and start the set; verify all questions are rendered and correct answers are not exposed before submission.
6. Submit answers; verify the score is calculated server-side and the result page shows each prompt, the submitted answer, correctness, and expected answer for mistakes.
7. Configure an AI provider, generate questions from a saved material, and verify the generated set appears in Practice. Also verify manual tests still work when AI is unavailable.
8. Review due flashcards using Again, Hard, Good and Easy; verify each review updates its schedule.
9. Open Progress; verify subject/material/question/test counts and average score match the data created above.
10. Edit and delete a subject; verify its study materials are removed. Delete a question set; verify its attempts and dependent flashcard review records are removed.
11. Attempt to access another user's subject, question set, attempt and flashcard; expect no data disclosure (404 or empty own-data response).
12. Configure the optional bootstrap administrator, log in, and verify the Admin link and aggregate overview appear. Log in as a Student and verify the Admin link is hidden and `GET /api/admin/overview` returns HTTP 403.
13. Test the navigation and forms at desktop and mobile widths, including keyboard-only navigation.

These are manual verification steps, not yet recorded as passed.

## Evidence

| Date | Commit | Environment / check | Result |
|---|---|---|---|
| 2026-12-02 | `d33f19e5` | GitHub Actions, Ubuntu 26.04, .NET SDK 10.0.404; restore, Release build, and test suite | Passed |

Local EF migration/application, API database startup, browser workflows, AI provider request, security and accessibility checks remain unverified. Record their date, commit SHA, environment, command or request, actual result, and any failure details here after execution.
