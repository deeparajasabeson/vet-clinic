using VetClinic.Api.Data;

namespace VetClinic.Api.Chat;

public record ChatInput(List<ChatTurn>? Messages);

public static class ChatEndpoints
{
    private const int MaxTurns = 20;

    public static void MapChat(this WebApplication app) =>
        app.MapPost("/api/chat", async (
            ChatInput input, ChatAssistant assistant, DailyBudget budget, ClinicDbContext db,
            ILogger<ChatAssistant> log, HttpContext http) =>
        {
            var ct = http.RequestAborted;
            if (!IsValid(input.Messages))
            {
                http.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }
            if (!budget.TryUse())
            {
                http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                return;
            }

            // The reply is sent as plain text, a piece at a time, as Claude writes it.
            http.Response.ContentType = "text/plain; charset=utf-8";
            try
            {
                await foreach (var piece in assistant.Reply(input.Messages!, db, ct))
                {
                    await http.Response.WriteAsync(piece, ct);
                    await http.Response.Body.FlushAsync(ct);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // The visitor closed the page.
            }
            catch (Exception ex)
            {
                log.LogError(ex, "Chat assistant request failed");
                if (!http.Response.HasStarted)
                    http.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                else
                    await http.Response.WriteAsync("\n(The reply was cut off. Please try again or call us.)", ct);
            }
        }).RequireRateLimiting("chat");

    // Keeps requests small: a short history, short questions, and turns that alternate.
    private static bool IsValid(List<ChatTurn>? turns) =>
        turns is { Count: > 0 and <= MaxTurns } && turns.Count % 2 == 1 &&
        turns.Select((t, i) =>
            t is not null && !string.IsNullOrWhiteSpace(t.Content) &&
            t.Role == (i % 2 == 0 ? "user" : "assistant") &&
            t.Content.Length <= (i % 2 == 0 ? 500 : 4000)).All(ok => ok);
}

/// <summary>Caps the number of chat requests per day, across all visitors, to limit API spend.</summary>
public class DailyBudget(IConfiguration config)
{
    private readonly int _limit = config.GetValue("Chat:DailyLimit", 200);
    private readonly Lock _lock = new();
    private DateOnly _day;
    private int _used;

    public bool TryUse()
    {
        lock (_lock)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (today != _day) (_day, _used) = (today, 0);
            if (_used >= _limit) return false;
            _used++;
            return true;
        }
    }
}
