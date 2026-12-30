using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using VetClinic.Api.Data;

namespace VetClinic.Api.Auth;

public static class AuthSetup
{
    public const string BuiltInAdmin = "admin";
    public const int MinPasswordLength = 10;

    public static void AddClinicAuth(this IServiceCollection services)
    {
        services.AddSingleton<TokenService>();
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<TokenService>((o, tokens) =>
            {
                o.MapInboundClaims = false;
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = TokenService.Issuer,
                    ValidAudience = TokenService.Audience,
                    IssuerSigningKey = tokens.Key,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "name",
                    RoleClaimType = "role"
                };
                // A deleted user, or one whose role changed, loses access at once.
                o.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var db = context.HttpContext.RequestServices.GetRequiredService<ClinicDbContext>();
                        var id = int.TryParse(context.Principal?.FindFirst("sub")?.Value, out var value) ? value : 0;
                        var role = context.Principal?.FindFirst("role")?.Value;
                        if (!await db.Users.AnyAsync(u => u.Id == id && u.Role == role))
                            context.Fail("This account no longer has access.");
                    }
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(Roles.Staff, p => p.RequireRole(Roles.Staff, Roles.Admin))
            .AddPolicy(Roles.Admin, p => p.RequireRole(Roles.Admin));
    }

    /// <summary>
    /// Creates the built-in "admin" account from Admin:Password, and updates its
    /// password when that setting changes.
    /// </summary>
    public static async Task SyncBuiltInAdminAsync(this WebApplication app)
    {
        var password = app.Configuration["Admin:Password"];
        if (password is null || password.Length < MinPasswordLength)
        {
            app.Logger.LogWarning("Admin:Password is not set (or is under {Length} characters).", MinPasswordLength);
            return;
        }

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        var admin = await db.Users.SingleOrDefaultAsync(u => u.Username == BuiltInAdmin);
        if (admin is null)
        {
            admin = new User { Username = BuiltInAdmin, Role = Roles.Admin };
            db.Users.Add(admin);
        }
        else if (hasher.VerifyHashedPassword(admin, admin.PasswordHash, password) != PasswordVerificationResult.Failed)
        {
            return;
        }
        else
        {
            // New password: sign out every browser still using the old one.
            await db.RefreshTokens.Where(t => t.UserId == admin.Id).ExecuteDeleteAsync();
        }
        admin.PasswordHash = hasher.HashPassword(admin, password);
        await db.SaveChangesAsync();
    }
}
