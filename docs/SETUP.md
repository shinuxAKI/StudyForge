# StudyForge — local setup

## Prerequisites
- .NET 10 SDK
- Visual Studio 2026 with the ASP.NET and web development workload, or the .NET CLI
- Git

SQLite is included through the EF Core SQLite provider; a separate SQL Server installation is not required.

## Solution projects
- `StudyForge.API` — ASP.NET Core Web API, Swagger, Identity and JWT bearer authentication.
- `StudyForge.Web` — separate ASP.NET Core MVC frontend.
- `StudyForge.Domain` — domain layer.
- `StudyForge.Application` — use cases and application contracts.
- `StudyForge.Infrastructure` — Identity persistence, EF Core and SQLite.
- `StudyForge.Tests` — automated tests.

## Database configuration
The API reads the connection string named `StudyForgeDb`. The default is a local SQLite file named `studyforge.db` in the API working directory:

```json
"ConnectionStrings": {
  "StudyForgeDb": "Data Source=studyforge.db"
}
```

You can override it with User Secrets or the `ConnectionStrings__StudyForgeDb` environment variable. For example:

```powershell
$env:ConnectionStrings__StudyForgeDb = "Data Source=C:\StudyForgeData\studyforge.db"
```

Create the parent directory before starting the API if you use a custom file path. Back up the database file to back up local StudyForge data.

## JWT signing key
The signing key is deliberately excluded from source control. A local key is already stored in User Secrets if you followed the setup steps. To replace it, use a randomly generated secret of at least 32 UTF-8 bytes:

```powershell
dotnet user-secrets set "Jwt:SigningKey" "replace-this-with-a-random-secret-at-least-32-bytes-long" --project src/StudyForge.API
```

Never commit signing keys or share them in screenshots or logs.

## Optional administrator bootstrap
The API always creates the Student and Admin roles. To create a first administrator account, configure both bootstrap values in User Secrets before starting the API:

```powershell
dotnet user-secrets set "AdminBootstrap:Email" "admin@example.com" --project src/StudyForge.API
dotnet user-secrets set "AdminBootstrap:Password" "Use-a-unique-strong-password" --project src/StudyForge.API
dotnet user-secrets set "AdminBootstrap:DisplayName" "StudyForge Admin" --project src/StudyForge.API
```

The bootstrap account is created only if the email does not already exist, and the Admin role is assigned on API startup. Do not use the example password; choose a unique password and keep it private. Remove the bootstrap password secret after the first administrator has been created if you no longer need bootstrap behavior.

## Restore, build and test
From the repository root:

```powershell
dotnet restore StudyForge.sln
dotnet build StudyForge.sln --no-restore --configuration Release
dotnet test StudyForge.sln --no-build --configuration Release
```

## Database migrations
The EF Core model includes ASP.NET Core Identity, refresh tokens, subjects, study materials, question sets, questions/options, test attempts/answers, and flashcard review schedules.

No generated migration is currently committed. If this is a fresh checkout, generate the initial SQLite schema once:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.15
dotnet ef migrations add InitialSqliteSchema --project src/StudyForge.Infrastructure --startup-project src/StudyForge.API --output-dir Persistence/Migrations
dotnet ef database update --project src/StudyForge.Infrastructure --startup-project src/StudyForge.API
```

If `dotnet-ef` is already installed, use `dotnet tool update --global dotnet-ef --version 10.0.15` instead of the install command.

If you already have an initial SQLite migration and database, do not recreate it or delete your database. Add a follow-up migration for the flashcard review table/model change and apply it:

```powershell
dotnet ef migrations add AddFlashcardReviews --project src/StudyForge.Infrastructure --startup-project src/StudyForge.API --output-dir Persistence/Migrations
dotnet ef database update --project src/StudyForge.Infrastructure --startup-project src/StudyForge.API
```

Do not reuse SQL Server migrations with SQLite. Back up any database containing data before applying schema changes. Apply migrations before starting the API.

## Run the API
```powershell
dotnet run --project src/StudyForge.API
```

Open Swagger at the HTTPS URL printed by the API process, followed by `/swagger`.

## Run the web frontend
In a second terminal:

```powershell
dotnet run --project src/StudyForge.Web
```

The API URL used by the web project is configured in `src/StudyForge.Web/appsettings.json`. Update it to match the API HTTPS URL printed by your local run profile.

## Main user workflow
1. Register or log in.
2. Create a subject and add study material in My workspace.
3. Generate AI questions from a material (requires provider configuration), or create a manual multiple-choice practice set.
4. Open Practice, start a set, submit answers, and review the score.
5. Use Progress to see activity and Flashcards to review due questions.

## Configuration notes
AI question generation requires a compatible chat-completions endpoint, model name, and API key. Configure all three with User Secrets (replace the example values with the provider details for your account):

```powershell
dotnet user-secrets set "AI:Endpoint" "https://your-provider.example/v1/chat/completions" --project src/StudyForge.API
dotnet user-secrets set "AI:Model" "your-model-name" --project src/StudyForge.API
dotnet user-secrets set "AI:ApiKey" "your-secret-api-key" --project src/StudyForge.API
```

Keep provider credentials out of source control. If AI is not configured or the provider is unavailable, manual question sets and test workflows remain available.

See [DAY-4-AUTHENTICATION.md](DAY-4-AUTHENTICATION.md) for authentication details and [TESTING.md](TESTING.md) for verification steps.
