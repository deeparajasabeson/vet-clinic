using System.Net.Http.Headers;
using System.Text;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using VetClinic.Api.Models;

namespace VetClinic.Api.Notifications;

public class Notifier(IOptions<NotificationOptions> options, IHttpClientFactory http)
{
    private readonly NotificationOptions _options = options.Value;

    public bool EmailConfigured => _options.Email.IsConfigured;
    public bool SmsConfigured => _options.Sms.IsConfigured;

    public async Task SendEmailAsync(AppointmentRequest request, CancellationToken ct)
    {
        var settings = _options.Email;
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress("Blue Paws Website", settings.Username));
        message.To.Add(MailboxAddress.Parse(settings.To));
        if (MailboxAddress.TryParse(request.Email, out var replyTo)) message.ReplyTo.Add(replyTo);
        message.Subject = $"New appointment request from {request.Name.ReplaceLineEndings(" ")}";
        message.Body = new TextPart("plain")
        {
            Text = $"""
                Name:     {request.Name}
                Phone:    {request.Phone}
                Email:    {request.Email}
                Received: {request.CreatedAtUtc:yyyy-MM-dd HH:mm} UTC

                {request.Message ?? "(no message)"}
                """
        };

        // Encryption is required everywhere except a test server on this machine.
        var security = settings.Port == 465 ? SecureSocketOptions.SslOnConnect
            : settings.Host is "localhost" or "127.0.0.1" ? SecureSocketOptions.None
            : SecureSocketOptions.StartTls;
        using var smtp = new SmtpClient { Timeout = 15_000 };
        await smtp.ConnectAsync(settings.Host, settings.Port, security, ct);
        // Google displays app passwords in groups; the spaces are not part of the password.
        var password = settings.Host == "smtp.gmail.com"
            ? string.Concat(settings.Password.Where(c => !char.IsWhiteSpace(c)))
            : settings.Password;
        await smtp.AuthenticateAsync(settings.Username, password, ct);
        await smtp.SendAsync(new SendRequest(message), ct);
        await smtp.DisconnectAsync(true, ct);
    }

    public async Task SendSmsAsync(AppointmentRequest request, CancellationToken ct)
    {
        var settings = _options.Sms;
        using var post = new HttpRequestMessage(HttpMethod.Post,
            $"{settings.BaseUrl.TrimEnd('/')}/2010-04-01/Accounts/{Uri.EscapeDataString(settings.AccountSid)}/Messages.json");
        post.Headers.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.ASCII.GetBytes($"{settings.AccountSid}:{settings.AuthToken}")));
        post.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["To"] = settings.To,
            ["From"] = settings.From,
            ["Body"] = $"Blue Paws: new appointment request from {request.Name}, {request.Phone}. See the admin screen for details."
        });

        var client = http.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(15);
        using var response = await client.SendAsync(post, ct);
        response.EnsureSuccessStatusCode();
    }
}
