# Blue Paws Family Veterinary: landing page

Angular 22 front end, .NET 10 minimal API, SQL Server (Entity Framework Core).

## Run locally

Needs the .NET 10 SDK, Node.js and SQL Server on `localhost` with Windows authentication.
The connection string is in `api/appsettings.json`.

Terminal 1 (API on http://localhost:5080; creates the `VetClinicDb` database on first run):

```powershell
dotnet run --project api
```

Terminal 2 (site on http://localhost:4200):

```powershell
npm --prefix client install
npm --prefix client start
```

## Set up the admin screen and alerts

Run these from the `api` folder, with your own values in place of the `<...>` parts.
They are stored in .NET user secrets, outside the project. Restart the API afterwards.

Admin screen at http://localhost:4200/admin. Sign in as `admin` with the password you set here (10 characters or more):

```powershell
dotnet user-secrets set "Admin:Password" "<choose a password>"
```

Email to deeparajasabeson@gmail.com, sent through Gmail. Turn on 2-Step Verification,
then create an app password at https://myaccount.google.com/apppasswords:

```powershell
dotnet user-secrets set "Notifications:Email:Username" "<sending Gmail address>"
```

```powershell
dotnet user-secrets set "Notifications:Email:Password" "<app password>"
```

Text to +1-678-662-9052, sent through [Twilio](https://www.twilio.com). The number must be able
to receive texts (not a plain landline). US senders must complete Twilio's registration
(A2P 10DLC, or toll-free verification) before texts are reliably delivered.

```powershell
dotnet user-secrets set "Notifications:Sms:AccountSid" "<account SID>"
```

```powershell
dotnet user-secrets set "Notifications:Sms:AuthToken" "<auth token>"
```

```powershell
dotnet user-secrets set "Notifications:Sms:From" "<your Twilio number, like +15551234567>"
```

User secrets are read only in Development. In production set the same names as environment
variables, with `__` in place of `:` (for example `Admin__Password`).

Recipients are set in `api/appsettings.json`. Each alert is tried 3 times, about a minute apart.
The admin screen shows the result, and **Send alerts again** retries requests that were not delivered.
<img width="1280" height="853" alt="image" src="https://github.com/user-attachments/assets/1f6d9a11-a2ab-4056-a32e-013b3319c72c" />

## Chat assistant

The "Ask a question" button on the website opens an AI assistant (Claude) that answers from the
clinic's address, phone, services and prices. It does not book appointments or give medical advice.

It needs a Claude API key from the [Claude Console](https://platform.claude.com) with billing set up.
Run this from the `api` folder, then restart the API:

```powershell
dotnet user-secrets set "Anthropic:ApiKey" "<your API key>"
```

In production set the environment variable `ANTHROPIC_API_KEY` instead. Without a key the chat box
asks visitors to call.

- `Chat:Model` in `api/appsettings.json` chooses the model (default `claude-opus-5-6`). A smaller model
  such as `claude-haiku-5-5` costs much less per reply.
- `Chat:DailyLimit` caps requests per day for all visitors together (default 200, reset on restart).
  Each visitor is also limited to 10 per minute.
- Visitors' chat messages are sent to Anthropic. This site does not store them. Claude Opus 5.6
  requires 30-day data retention on the Claude account. Mention the assistant in your privacy policy.

## Sign-in and permissions

| Action | Staff | Admin |
| --- | :-: | :-: |
| View requests, change status, resend alerts | yes | yes |
| Delete requests | no | yes |
| Add and delete accounts | no | yes |

- Admins add accounts at the bottom of the admin screen. The built-in `admin` account cannot be deleted,
  and its password always follows the `Admin:Password` setting.
- Signing in returns a JWT access token (15 minutes), sent as `Authorization: Bearer <token>`.
  It is kept in memory only.
- An HttpOnly cookie holds a refresh token, which works once and is replaced each time.
  A session ends after 8 hours. Only hashes of passwords and refresh tokens are stored.
- Outside Development the API will not start without `Jwt:Key` (at least 32 random characters).
  Set it as the environment variable `Jwt__Key`.

## Where things are

| What | File |
| --- | --- |
| Page layout and testimonials | `client/src/app/landing.html`, `landing.ts` |
| Admin screen | `client/src/app/admin/`, `api/Admin/` |
| Sign-in, tokens and roles | `api/Auth/`, `client/src/app/admin/auth.ts` |
| Email and text alerts | `api/Notifications/` |
| Appointment form | `client/src/app/appointment-form.*` |
| Chat assistant | `api/Chat/`, `client/src/app/chat-widget.*` |
| Colors and styles | `client/src/styles.scss` |
| Services and prices (seed data) | `api/Data/ClinicDbContext.cs` |
| API endpoints | `api/Program.cs` |
| SQL script for the database | `database/schema.sql` |

To change a price, edit the seed data and run these from the `api` folder, then restart the API:

```powershell
dotnet tool restore
dotnet ef migrations add UpdatePrices
```

## Before going live

- Set up the admin password, `Jwt:Key` and alerts (above). Give each staff member their own account.
- Replace the sample clinic name, prices, testimonials, stock photos and social media links.
- Images load from Unsplash and randomuser.me. Use the clinic's own, hosted with the site.
- Apply `database/schema.sql` to the production database (migrations run automatically only in Development).
- Build the site with `npm --prefix client run build`, copy `client/dist/client/browser/*` into `api/wwwroot`, then `dotnet publish api -c Release`.
- Serve over HTTPS. Behind a reverse proxy, configure forwarded headers so the form's rate limit applies per visitor.

---

# Design document

Version 1.2, December 29, 2026. Also available as a
[PDF](docs/BluePaws-Design-Document.pdf).

| Item | Detail |
| --- | --- |
| Clinic address | 1115 Promontory Drive, Marietta, GA 30062 |
| Stack | Angular 22, .NET 10 minimal API, SQL Server, Entity Framework Core 10 |
| Status | Runs locally; not deployed. Email alerts tested with Gmail. Text alerts await Twilio toll-free verification. |

"Blue Paws", the prices and the testimonials are sample content to be replaced before launch.

## 1. Purpose and scope

A landing page for a family veterinary clinic that presents services and prices and collects
appointment requests. Staff are alerted to each request and manage it on a protected admin screen.

| User | Needs |
| --- | --- |
| Visitor | Read about the clinic, see prices, find it on a map, call, or request an appointment. No sign-in. |
| Staff | View requests, update their status, resend failed alerts. |
| Admin | Everything Staff can do, plus delete requests and manage accounts. |

**Out of scope today:** online calendar booking, payments, patient records, customer accounts and messages to customers.

## 2. Architecture

A single-page Angular application calls a .NET API. The API owns the database and all calls to the mail and text providers.

```mermaid
flowchart LR
  B["Browser<br/>Angular 22 app"] -->|/api| A[".NET 10 API<br/>REST, JWT, notification worker"]
  A -->|EF Core| D[("SQL Server<br/>VetClinicDb")]
  A -->|email| G["Gmail SMTP"]
  A -->|text| T["Twilio REST API"]
  A -->|chat| L["Claude API"]
  B -->|loads| C["Google Maps and fonts<br/>Unsplash, randomuser"]
```

In development the Angular server proxies `/api` to port 5080. In production the built Angular files
are served from the API's `wwwroot`, so both share one origin.

## 3. Front end

- Top bar: phone, address and social media icons (links are placeholders).
- Sticky header with a text logo and a menu that scrolls to Home, About, Services & Prices, Testimonials and Location.
- Hero with the appointment form (name, phone, email, message, Send).
- About, service cards with prices, testimonials with photos, map with directions, footer.
- Fixed bottom bar: "Call to make an appointment" with +1-678.662.9052.

**Visual design:** navy `#0B2A4A`, blue `#1F5F99`, light blue `#DBEAFA` on white. Playfair Display for
headings, Inter for text. The layout adapts at 960px and 640px; smooth scrolling is off when the visitor
prefers reduced motion.

| Component or service | Responsibility |
| --- | --- |
| Landing | Public page; loads services and prices from the API |
| AppointmentForm | Reactive form, validation, sending and success states |
| ChatWidget | Chat box; shows the reply as it arrives and keeps the history in the browser |
| Admin | Sign-in, request list, filters, status changes; refreshes every 15 seconds |
| Users | Account management, shown to admins only |
| Auth, authInterceptor | Holds the access token in memory, adds it to admin calls, renews it once on 401 |
| ClinicApi, AdminApi | Typed HTTP calls |

Routes: `/` (landing) and `/admin` (loaded on demand).

## 4. API

| Method and path | Access | Purpose |
| --- | --- | --- |
| `GET /api/services` | Public | Services and prices in display order |
| `POST /api/appointments` | Public, 5 per minute | Save a request (201) |
| `POST /api/chat` | Public, 10 per minute and a daily cap | Stream the assistant's reply as plain text |
| `POST /api/auth/login` | 5 per minute | Return access token and set refresh cookie |
| `POST /api/auth/refresh` | Refresh cookie | Rotate the refresh token, return a new access token |
| `POST /api/auth/logout` | Refresh cookie | Revoke the refresh token |
| `GET /api/admin/appointments` | Staff, Admin | Latest 500 requests and alert setup state |
| `PUT /api/admin/appointments/{id}/status` | Staff, Admin | New, Contacted, Scheduled or Closed |
| `POST /api/admin/appointments/{id}/resend` | Staff, Admin | Queue undelivered alerts again |
| `DELETE /api/admin/appointments/{id}` | Admin | Permanently delete a request |
| `GET`, `POST /api/admin/users` | Admin | List and add accounts |
| `DELETE /api/admin/users/{id}` | Admin | Remove an account (not `admin` or yourself) |

Input is checked in the browser and again by the API:

| Field | Rule |
| --- | --- |
| Name | Required, 2 to 100 characters |
| Phone | Required, at least 7 characters of digits and phone punctuation, up to 30 |
| Email | Required, valid address, up to 200 |
| Message | Optional, up to 1000 |

Invalid input returns 400 and too many requests return 429. Unhandled errors return a problem response without internal details.

## 5. Data model

```mermaid
erDiagram
  Users ||--o{ RefreshTokens : has
  Users {
    int Id PK
    string Username UK
    string PasswordHash
    string Role
  }
  RefreshTokens {
    int Id PK
    int UserId FK
    string TokenHash UK
    datetime ExpiresUtc
  }
  Services {
    int Id PK
    string Name
    string Description
    decimal Price
    bool IsStartingPrice
    int SortOrder
  }
  AppointmentRequests {
    int Id PK
    string Name
    string Phone
    string Email
    string Message
    datetime CreatedAtUtc
    string Status
    string EmailStatus
    string SmsStatus
    int EmailAttempts
    int SmsAttempts
    datetime LastAttemptUtc
  }
```

Status values are stored as text. Deleting a user deletes their refresh tokens. Schema changes are EF Core
migrations; `database/schema.sql` is an idempotent script for production. Services are seeded by migration.

| Service | Sample price |
| --- | --- |
| Wellness Exam | $65 |
| Vaccinations | from $28 |
| Dental Cleaning | from $285 |
| Spay & Neuter | from $250 |
| Diagnostics & Lab | from $95 |
| Microchipping | $55 |

## 6. Key flows

**Appointment request and alerts**

1. The visitor submits the form; the API validates and saves it with both alerts Pending.
2. The API replies at once, so a slow provider never delays or loses a request.
3. A background worker checks every 5 seconds and sends email and text separately.
4. A failure is retried after at least a minute, up to 3 attempts, then marked Failed.
5. A channel without settings is marked "Not set up". Staff can resend from the admin screen.

**"Sent" means the provider accepted the message, not that it arrived.** For example, Twilio can accept a text that a carrier later blocks.

**Sign-in and session**

1. The API checks the password hash and returns a 15-minute JWT plus a refresh token in a cookie.
2. Admin calls send the JWT as a Bearer token.
3. When it expires, the app trades the cookie for a new JWT and new refresh token, then retries.
4. The session ends at sign-out or 8 hours after sign-in.

## 7. Security and privacy

| Area | Design |
| --- | --- |
| Passwords | Salted PBKDF2 hashes (ASP.NET PasswordHasher); 10 characters minimum |
| Access token | HMAC-SHA256 JWT with issuer and audience checks; kept in memory only |
| Revocation | Each admin call confirms the account still exists with the same role |
| Refresh token | Random, single use, only its hash stored; cookie is HttpOnly, SameSite=Strict, limited to `/api/auth`, Secure over HTTPS |
| Abuse | Rate limits on the public form and sign-in; same response time for unknown users |
| Secrets | .NET user secrets in development, environment variables in production; none in source files |
| Personal data | Name, phone, email and message are stored in SQL Server and included in the email alert; the text carries name and phone |

## 8. Configuration and deployment

| Setting | Purpose |
| --- | --- |
| `ConnectionStrings:Clinic` | SQL Server connection |
| `Admin:Password` | Password of the built-in `admin` account |
| `Anthropic:ApiKey` | Claude API key for the chat assistant (secret) |
| `Chat:Model`, `Chat:DailyLimit` | Assistant model and daily request cap |
| `Jwt:Key` | Signing key, 32+ characters; required outside Development |
| `Notifications:Email:Host`, `Port`, `To` | Mail server and recipient |
| `Notifications:Email:Username`, `Password` | Gmail address and app password (secret) |
| `Notifications:Sms:AccountSid`, `AuthToken`, `From` | Twilio account and sending number (secret) |
| `Notifications:Sms:To` | Number that receives texts |

For commands to run and deploy the site, see [Run locally](#run-locally) and [Before going live](#before-going-live).

## 9. Testing

| What | Latest result (December 29 or 30, 2026) | Kept in the project? |
| --- | --- | --- |
| Angular unit test (form and call bar present) | Passed | Yes |
| 22 sign-in and permission checks against a temporary database | All passed | No |
| Browser checks: menu, services, map, form, admin, roles, mobile width | Passed | No |
| Real Gmail email | Accepted by Gmail | Not applicable |
| Real Twilio text | Accepted, then undelivered: error 30032 | Not applicable |
| Chat box against a stand-in API (reply, error, mobile width) | Passed | No |
| Chat endpoint against a stand-in Claude server, 16 checks (below) | All passed on December 30 | Yes |
| Real Claude reply | Not yet tested: on December 30 the API refused the request because the account had no credit | Yes |

There is no .NET test project yet. The chat tests are Python scripts in `tests/chat/`. They need
Python, the client packages and SQL Server on `localhost`, and were run on Windows. Each uses a
separate `VetClinicDb_ChatTest` database and removes it afterwards. Run from the repository root,
with nothing else on ports 5080, 4300 and 5999:

```powershell
python tests/chat/stand_in_test.py      # free: a stand-in replaces the Claude API
python tests/chat/real_test.py --yes    # paid: asks Claude four questions; read the answers yourself
```

| Stand-in test area | Checks that passed |
| --- | --- |
| Replies | Reply returned; arrives in pieces; refusal message shown through the website proxy |
| Request to Claude | Model and limits; fallback setting; all six prices; safety instructions |
| Errors | A service error and a rejected key return 503 without details |
| Input | Empty, blank, over 500 characters and wrong turn order rejected, and never sent to Claude |
| Limits | 11th request in a minute blocked; daily cap (tested at 2) |

## 10. Limitations and next steps

| Limitation | Suggested next step |
| --- | --- |
| Text alerts blocked until the toll-free number is verified | Finish verification, then send a test and check delivery |
| No delivery receipts | Record Twilio status callbacks |
| Sample name, prices, testimonials, photos, social links | Replace with real content before launch |
| Images load from third-party sites | Host the clinic's own images |
| Users cannot change their own password; no audit log | Add both before wider staff use |
| Rate limits and alert worker assume one API instance | Use a shared store and job locking before scaling out |
| Requests are kept indefinitely; list shows latest 500 | Set a retention period and add paging |
| Few automated tests | Add tests for sign-in and the admin API, and a build pipeline |

## 11. Screenshots

### Home page
![Home page with top bar, menu, appointment form and call bar](docs/images/home.jpg)

### About section
![About section with a photo of two dogs and key points](docs/images/about.jpg)

### Services & Prices section
![Six service cards with sample prices](docs/images/services.jpg)

### Testimonials section
Sample testimonials with stock portraits, to be replaced before launch.

![Three sample testimonials](docs/images/testimonials.jpg)

### Location section
![Address, phone, directions button and map](docs/images/location.jpg)

### Admin screen
The requests are made-up sample data, and the Sent labels come from local test servers.

![Admin screen listing appointment requests](docs/images/admin.jpg)
