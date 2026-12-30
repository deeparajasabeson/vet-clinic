using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using VetClinic.Api.Admin;
using VetClinic.Api.Auth;
using VetClinic.Api.Chat;
using VetClinic.Api.Data;
using VetClinic.Api.Models;
using VetClinic.Api.Notifications;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ClinicDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Clinic")));
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.Configure<NotificationOptions>(builder.Configuration.GetSection("Notifications"));
builder.Services.AddHttpClient();
builder.Services.AddSingleton<Notifier>();
builder.Services.AddHostedService<NotificationWorker>();

builder.Services.AddClinicAuth();
builder.Services.AddSingleton<ChatAssistant>();
builder.Services.AddSingleton<DailyBudget>();

// Limit how often one visitor can submit the form, try a password or use the chat.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    foreach (var policy in new[] { "appointments", "login" })
        o.AddPolicy(policy, http => RateLimitPartition.GetFixedWindowLimiter(
            http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy("chat", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

app.UseExceptionHandler();

// Serves the built Angular app if it has been copied into wwwroot.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// In development the database is created and updated automatically.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<ClinicDbContext>().Database.Migrate();
}
await app.SyncBuiltInAdminAsync();

app.MapGet("/api/services", async (ClinicDbContext db) =>
    await db.Services.AsNoTracking().OrderBy(s => s.SortOrder).ToListAsync());

app.MapPost("/api/appointments", async (AppointmentInput input, ClinicDbContext db) =>
{
    var request = new AppointmentRequest
    {
        Name = input.Name.Trim(),
        Phone = input.Phone.Trim(),
        Email = input.Email.Trim(),
        Message = string.IsNullOrWhiteSpace(input.Message) ? null : input.Message.Trim(),
        CreatedAtUtc = DateTime.UtcNow
    };
    db.AppointmentRequests.Add(request);
    await db.SaveChangesAsync();
    return Results.Created((string?)null, new { request.Id });
}).RequireRateLimiting("appointments");

app.MapChat();
app.MapAuth();
app.MapUsers();
app.MapAdmin();

// Unknown API paths are a 404; any other path (such as /admin) loads the Angular app.
app.Map("/api/{**rest}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();
