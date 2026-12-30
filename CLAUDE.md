# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Website for "Blue Paws Family Veterinary" (sample content): a public landing page with an appointment
form and AI chat box, plus a protected admin screen. Angular 22, .NET 10 minimal API, EF Core 10,
SQL Server.

`README.md` has setup, the API table, the data model and the full design. Read it before larger changes.

## Environment

The development machine, as checked on December 30, 2026:

- Windows 11 Pro with Windows PowerShell 5.1, so no `&&` or `||` between commands.
- .NET SDK 10.0.402 (`global.json` allows later patches only), Node 24, npm 12.
- Python 3.15, needed only for `tests/chat/`. Playwright is not installed.
- SQL Server is the default instance (`MSSQLSERVER` service) on `localhost`.
- Port 4200 is sometimes taken by an unrelated Angular app. Check what is serving it before testing
  against it, leave that app running, and start this site with `npm --prefix client start -- --port 4300`.
- Email and text alert secrets are set, so assume a new appointment sends real messages.
- The API key is read from user secrets in Development. Never pass it on a command line that is
  logged or shared.
- Git's "LF will be replaced by CRLF" warnings are expected.

## Commands

Run from the repository root, in PowerShell. SQL Server must be on `localhost` with Windows
authentication; the API creates and migrates `VetClinicDb` in Development.

```powershell
dotnet run --project api          # API on http://localhost:5080
npm --prefix client install
npm --prefix client start         # site on http://localhost:4200, proxies /api to 5080
```

Checks:

```powershell
dotnet build api
npm --prefix client run build
npm --prefix client test -- --watch=false
```

To run a single client test:

```powershell
npm --prefix client test -- --watch=false --include src/app/landing.spec.ts  # one file
npm --prefix client test -- --watch=false --filter "call bar"                # by test name
```

There is no lint script. The only API tests cover the chat assistant: `python tests/chat/stand_in_test.py` (free, uses a
stand-in for Claude). `tests/chat/real_test.py` makes paid calls, so ask before running it. Check
other API changes by calling the running endpoints.

## Layout

| Path | Contents |
| --- | --- |
| `api/Program.cs` | Startup, rate limits, public endpoints |
| `api/Auth/`, `api/Admin/` | JWT sign-in, accounts, admin endpoints |
| `api/Chat/` | `/api/chat` and the Claude system prompt |
| `api/Notifications/` | Email (Gmail SMTP) and text (Twilio), sent by a background worker |
| `api/Data/ClinicDbContext.cs` | Model configuration and service/price seed data |
| `client/src/app/` | Standalone components: `landing`, `appointment-form`, `chat-widget`, `admin/` |
| `client/src/styles.scss` | All styles |
| `database/schema.sql` | Idempotent production schema script |

## How the pieces connect

- **Alerts:** the appointment row is the queue. It is saved as `Pending`, and `NotificationWorker`
  polls every 5 s, with 3 attempts per channel. This assumes a single API instance.
- **Chat:** the reply is streamed as plain text, so `chat-widget.ts` uses `fetch`, not `HttpClient`.
  History and length limits are split between it and `ChatEndpoints.cs`; change them together.
  Prices in the system prompt come from the database.
- **Validation:** API rules are on the input records (`Models.cs`, `UserModels.cs`), column lengths
  in `ClinicDbContext.cs`, and browser rules in the Angular forms.
- **Enums** are strings both in JSON and in the database.
- **Auth:** the `Staff` policy includes Admins. Every token is rechecked against the user's row. The
  `admin` account's password is synced from `Admin:Password` at startup.
- **Production:** the API serves the built client from `wwwroot`, and migrations are not applied
  automatically.

## Conventions

- API: minimal API endpoints grouped in `Map...` extension methods, one folder per feature.
  Errors must not expose internal details.
- Client: standalone components and signals; `/admin` is lazy loaded. Formatting follows `client/.prettierrc`.
- Validate input in both the browser and the API.
- The access token stays in memory only. The refresh token is an HttpOnly cookie, used once.
  Admin calls go under `/api/admin/` so the interceptor adds the token.
- Saving an appointment must never depend on email or SMS succeeding.

## Changing things

- **Database or prices:** edit the model or seed data, then run these from `api` and restart the API.
  Never edit an existing migration.

  ```powershell
  dotnet tool restore
  dotnet ef migrations add <Name>
  dotnet ef migrations script --idempotent -o ../database/schema.sql
  ```

- **Clinic name, address or phone:** hard-coded in many places, including client `.ts` files
  (`landing.ts`, `appointment-form.ts`, `chat-widget.ts`, `app.routes.ts`, `landing.spec.ts`),
  `index.html`, the templates, `ChatAssistant.cs`, `Notifier.cs` and the SMS recipient in
  `appsettings.json`. Search for all of them.
- **Chat assistant:** uses the official `Anthropic` C# SDK. The model comes from `Chat:Model` in
  `api/appsettings.json`. Keep the rate limit, daily cap, input limits and the no-diagnosis and
  emergency instructions. Calls with a real key cost money, so ask before making them.
  Without `Anthropic:ApiKey`, the SDK falls back to `ANTHROPIC_API_KEY` or an `ant auth login`
  profile, so a missing secret does not mean calls are free.
- **Docs:** update `README.md` when behavior, endpoints or settings change. The PDF in `docs/` is a
  separate copy of the design and does not update with it.

## Secrets and safety

- The GitHub repository is public. Never commit passwords, API keys or tokens.
- Secrets live in .NET user secrets (`Admin:Password`, `Anthropic:ApiKey`, `Notifications:*`,
  `Jwt:Key` outside Development). The developer sets them; don't ask for the values or print them.
- A new appointment can send a real email and text if alerts are configured. Ask before submitting
  test appointments.
- On Windows, a running API locks its build output, so stop your own API before rebuilding. If Smart
  App Control blocks the built DLL, report it; don't change security settings.
- Commit or push only when asked.
