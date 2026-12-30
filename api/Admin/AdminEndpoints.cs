using Microsoft.EntityFrameworkCore;
using VetClinic.Api.Auth;
using VetClinic.Api.Data;
using VetClinic.Api.Models;
using VetClinic.Api.Notifications;

namespace VetClinic.Api.Admin;

public record StatusInput(RequestStatus Status);

public static class AdminEndpoints
{
    public static void MapAdmin(this WebApplication app)
    {
        var admin = app.MapGroup("/api/admin").RequireAuthorization(Roles.Staff);

        admin.MapGet("/appointments", async (ClinicDbContext db, Notifier notifier) => Results.Ok(new
        {
            emailConfigured = notifier.EmailConfigured,
            smsConfigured = notifier.SmsConfigured,
            requests = await db.AppointmentRequests.AsNoTracking()
                .OrderByDescending(a => a.CreatedAtUtc).Take(500).ToListAsync()
        }));

        admin.MapPut("/appointments/{id:int}/status", async (int id, StatusInput input, ClinicDbContext db) =>
        {
            if (!Enum.IsDefined(input.Status)) return Results.BadRequest();
            var changed = await db.AppointmentRequests.Where(a => a.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, input.Status));
            return changed == 0 ? Results.NotFound() : Results.NoContent();
        });

        // Queues again whatever has not been delivered yet.
        admin.MapPost("/appointments/{id:int}/resend", async (int id, ClinicDbContext db) =>
        {
            var request = await db.AppointmentRequests.FindAsync(id);
            if (request is null) return Results.NotFound();
            if (request.EmailStatus != NotificationStatus.Sent)
                (request.EmailStatus, request.EmailAttempts) = (NotificationStatus.Pending, 0);
            if (request.SmsStatus != NotificationStatus.Sent)
                (request.SmsStatus, request.SmsAttempts) = (NotificationStatus.Pending, 0);
            request.LastAttemptUtc = null;
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        admin.MapDelete("/appointments/{id:int}", async (int id, ClinicDbContext db) =>
        {
            var deleted = await db.AppointmentRequests.Where(a => a.Id == id).ExecuteDeleteAsync();
            return deleted == 0 ? Results.NotFound() : Results.NoContent();
        }).RequireAuthorization(Roles.Admin);
    }
}
