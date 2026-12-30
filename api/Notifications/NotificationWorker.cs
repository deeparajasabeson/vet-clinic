using Microsoft.EntityFrameworkCore;
using VetClinic.Api.Data;
using VetClinic.Api.Models;

namespace VetClinic.Api.Notifications;

/// <summary>
/// Sends pending notifications in the background, so a slow or broken mail or SMS
/// service never delays or loses a visitor's request.
/// </summary>
public class NotificationWorker(IServiceScopeFactory scopes, Notifier notifier, ILogger<NotificationWorker> log)
    : BackgroundService
{
    private const int MaxAttempts = 3;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        do
        {
            try
            {
                await SendPendingAsync(ct);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.LogError(e, "Could not process pending notifications");
            }
        } while (await timer.WaitForNextTickAsync(ct));
    }

    private async Task SendPendingAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();

        var retryBefore = DateTime.UtcNow.AddMinutes(-1);
        var pending = await db.AppointmentRequests
            .Where(a => a.EmailStatus == NotificationStatus.Pending || a.SmsStatus == NotificationStatus.Pending)
            .Where(a => a.LastAttemptUtc == null || a.LastAttemptUtc < retryBefore)
            .OrderBy(a => a.Id)
            .Take(20)
            .ToListAsync(ct);

        foreach (var request in pending)
        {
            request.LastAttemptUtc = DateTime.UtcNow;

            if (request.EmailStatus == NotificationStatus.Pending)
            {
                request.EmailAttempts++;
                request.EmailStatus = await TrySendAsync("email", notifier.EmailConfigured,
                    () => notifier.SendEmailAsync(request, ct), request.EmailAttempts, request.Id);
            }
            if (request.SmsStatus == NotificationStatus.Pending)
            {
                request.SmsAttempts++;
                request.SmsStatus = await TrySendAsync("SMS", notifier.SmsConfigured,
                    () => notifier.SendSmsAsync(request, ct), request.SmsAttempts, request.Id);
            }

            await db.SaveChangesAsync(ct);
        }
    }

    private async Task<NotificationStatus> TrySendAsync(
        string channel, bool configured, Func<Task> send, int attempt, int id)
    {
        if (!configured) return NotificationStatus.NotConfigured;
        try
        {
            await send();
            return NotificationStatus.Sent;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogWarning(e, "{Channel} for request {Id} failed (attempt {Attempt})", channel, id, attempt);
            return attempt >= MaxAttempts ? NotificationStatus.Failed : NotificationStatus.Pending;
        }
    }
}
