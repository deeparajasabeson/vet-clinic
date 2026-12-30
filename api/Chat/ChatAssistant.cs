using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using Anthropic;
using Anthropic.Models.Beta.Messages;
using Microsoft.EntityFrameworkCore;
using VetClinic.Api.Data;

namespace VetClinic.Api.Chat;

public record ChatTurn(string Role, string Content);

/// <summary>Answers visitors' questions with Claude, using only the clinic facts below.</summary>
public class ChatAssistant(IConfiguration config)
{
    private const string Refused =
        "Sorry, I can't help with that. Please call us at +1-678.662.9052.";

    private readonly AnthropicClient _client = CreateClient(config);

    // Without a configured key the SDK looks for ANTHROPIC_API_KEY or an `ant auth login` profile.
    private static AnthropicClient CreateClient(IConfiguration config) =>
        config["Anthropic:ApiKey"] is { Length: > 0 } key ? new() { ApiKey = key } : new();

    public async IAsyncEnumerable<string> Reply(
        IReadOnlyList<ChatTurn> turns, ClinicDbContext db, [EnumeratorCancellation] CancellationToken ct)
    {
        var model = config["Chat:Model"] ?? "claude-opus-5-6";
        // If the model declines, the API can retry on a fallback model (not offered for Haiku).
        var fallback = !model.Contains("haiku");

        var parameters = new MessageCreateParams
        {
            Model = model,
            MaxTokens = 4000,
            System = await SystemPrompt(db, ct),
            OutputConfig = new BetaOutputConfig { Effort = Effort.Low },
            Messages = turns.Select(ToMessage).ToList(),
        };
        if (fallback)
            parameters = parameters with { Betas = ["server-side-fallback-2026-07-01"], Fallbacks = new Default() };

        await foreach (var ev in _client.Beta.Messages.CreateStreaming(parameters, ct).WithCancellation(ct))
        {
            if (ev.TryPickContentBlockDelta(out var block) && block.Delta.TryPickText(out var text))
                yield return text.Text;
            else if (ev.TryPickDelta(out var end) && end.Delta.StopReason?.Raw() == "refusal")
                yield return "\n" + Refused;
        }
    }

    private static BetaMessageParam ToMessage(ChatTurn turn) => turn.Role == "assistant"
        ? new BetaAssistantMessageParam { Content = turn.Content }
        : new BetaUserMessageParam { Content = turn.Content };

    private static async Task<string> SystemPrompt(ClinicDbContext db, CancellationToken ct)
    {
        var services = await db.Services.AsNoTracking().OrderBy(s => s.SortOrder).ToListAsync(ct);
        var prices = new StringBuilder();
        foreach (var s in services)
            prices.AppendLine(CultureInfo.InvariantCulture,
                $"- {s.Name}: {(s.IsStartingPrice ? "from " : "")}${s.Price:0.##}. {s.Description}");

        return $"""
            You are the website assistant for Blue Paws Family Veterinary, a clinic for dogs and cats.
            Visitors are pet owners reading the clinic's website in a small chat window.

            Clinic facts:
            - Address: 1115 Promontory Drive, Marietta, GA 30062
            - Phone: +1-678.662.9052
            - On-site diagnostics, dentistry and surgery
            - Appointments: the "Request an Appointment" form at the top of the page, or by phone

            Services and prices (final cost depends on the pet's size, age and health):
            {prices}
            Answer from these facts. If something is not listed here, such as opening hours, insurance
            or a particular vet, say you don't have that information and suggest calling.

            You can't book, change or check appointments; point people to the form or the phone.
            You are not a veterinarian: don't diagnose or recommend medicines or doses. General pet
            care information is fine. If a pet may be in danger (for example trouble breathing,
            poisoning, heavy bleeding, seizures or a serious injury), say first to contact an
            emergency veterinary hospital right away.

            Keep replies short, usually under 80 words, in plain text without Markdown.
            """;
    }
}
