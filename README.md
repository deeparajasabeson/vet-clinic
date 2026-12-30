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
