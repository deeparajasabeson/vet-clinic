using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Api.Data;

namespace VetClinic.Api.Auth;

public static class AuthEndpoints
{
    private const string Cookie = "bluepaws.refresh";

    public static void MapAuth(this WebApplication app)
    {
        var auth = app.MapGroup("/api/auth");

        // Verified when the username is unknown, so both failures take as long.
        var dummyHash = new PasswordHasher<User>().HashPassword(null!, Guid.NewGuid().ToString());

        auth.MapPost("/login", async (LoginInput input, ClinicDbContext db, IPasswordHasher<User> hasher,
            TokenService tokens, HttpContext http) =>
        {
            var user = await db.Users.SingleOrDefaultAsync(u => u.Username == input.Username);
            var result = hasher.VerifyHashedPassword(user!, user?.PasswordHash ?? dummyHash, input.Password);
            if (user is null || result == PasswordVerificationResult.Failed) return Results.Unauthorized();

            await db.RefreshTokens.Where(t => t.ExpiresUtc < DateTime.UtcNow).ExecuteDeleteAsync();
            return await IssueAsync(user, DateTime.UtcNow.Add(TokenService.RefreshLifetime), db, tokens, http);
        }).RequireRateLimiting("login");

        // Trades the HttpOnly cookie for a new access token. Each refresh token works once.
        auth.MapPost("/refresh", async (ClinicDbContext db, TokenService tokens, HttpContext http) =>
        {
            if (!http.Request.Cookies.TryGetValue(Cookie, out var value)) return Results.Unauthorized();

            var hash = TokenService.Hash(value);
            var stored = await db.RefreshTokens.AsNoTracking().Include(t => t.User)
                .SingleOrDefaultAsync(t => t.TokenHash == hash);
            if (stored is null || stored.ExpiresUtc < DateTime.UtcNow) return Results.Unauthorized();

            // Only the request that actually removes the old token gets a new one.
            if (await db.RefreshTokens.Where(t => t.Id == stored.Id).ExecuteDeleteAsync() == 0)
                return Results.Unauthorized();

            // Keeps the original expiry: a session never outlives RefreshLifetime.
            return await IssueAsync(stored.User, stored.ExpiresUtc, db, tokens, http);
        });

        auth.MapPost("/logout", async (ClinicDbContext db, HttpContext http) =>
        {
            if (http.Request.Cookies.TryGetValue(Cookie, out var value))
            {
                var hash = TokenService.Hash(value);
                await db.RefreshTokens.Where(t => t.TokenHash == hash).ExecuteDeleteAsync();
            }
            http.Response.Cookies.Delete(Cookie, CookieOptions(http, null));
            return Results.NoContent();
        });
    }

    public static void MapUsers(this WebApplication app)
    {
        var users = app.MapGroup("/api/admin/users").RequireAuthorization(Roles.Admin);

        users.MapGet("/", async (ClinicDbContext db) =>
            await db.Users.OrderBy(u => u.Username).Select(u => new { u.Id, u.Username, u.Role }).ToListAsync());

        users.MapPost("/", async (NewUserInput input, ClinicDbContext db, IPasswordHasher<User> hasher) =>
        {
            if (await db.Users.AnyAsync(u => u.Username == input.Username))
                return Results.Problem("That username is already taken.", statusCode: StatusCodes.Status409Conflict);

            var user = new User { Username = input.Username, Role = input.Role };
            user.PasswordHash = hasher.HashPassword(user, input.Password);
            db.Users.Add(user);
            await db.SaveChangesAsync();
            return Results.Created((string?)null, new { user.Id, user.Username, user.Role });
        });

        users.MapDelete("/{id:int}", async (int id, ClinicDbContext db, ClaimsPrincipal current) =>
        {
            var user = await db.Users.FindAsync(id);
            if (user is null) return Results.NotFound();
            if (user.Username == AuthSetup.BuiltInAdmin || current.FindFirstValue("sub") == id.ToString())
                return Results.Problem("This account cannot be deleted.", statusCode: StatusCodes.Status409Conflict);

            db.Users.Remove(user);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }

    private static async Task<IResult> IssueAsync(User user, DateTime expires, ClinicDbContext db,
        TokenService tokens, HttpContext http)
    {
        var refresh = TokenService.NewRefreshToken();
        db.RefreshTokens.Add(new RefreshToken { UserId = user.Id, TokenHash = TokenService.Hash(refresh), ExpiresUtc = expires });
        await db.SaveChangesAsync();
        http.Response.Cookies.Append(Cookie, refresh, CookieOptions(http, expires));
        return Results.Ok(new { accessToken = tokens.CreateAccessToken(user), user.Username, user.Role });
    }

    private static CookieOptions CookieOptions(HttpContext http, DateTime? expires) => new()
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Strict,
        Secure = http.Request.IsHttps,
        Path = "/api/auth",
        Expires = expires
    };
}
