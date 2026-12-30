namespace VetClinic.Api.Notifications;

public class NotificationOptions
{
    public EmailOptions Email { get; set; } = new();
    public SmsOptions Sms { get; set; } = new();
}

public class EmailOptions
{
    public string Host { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;
    public string Username { get; set; } = "";
    /// <summary>For Gmail this is an app password. Keep it in user secrets.</summary>
    public string Password { get; set; } = "";
    public string To { get; set; } = "";

    public bool IsConfigured => Host != "" && Username != "" && Password != "" && To != "";
}

public class SmsOptions
{
    public string BaseUrl { get; set; } = "https://api.twilio.com";
    public string AccountSid { get; set; } = "";
    public string AuthToken { get; set; } = "";
    /// <summary>The Twilio number that sends the text.</summary>
    public string From { get; set; } = "";
    public string To { get; set; } = "";

    public bool IsConfigured => AccountSid != "" && AuthToken != "" && From != "" && To != "";
}
