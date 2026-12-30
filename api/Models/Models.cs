using System.ComponentModel.DataAnnotations;

namespace VetClinic.Api.Models;

public class Service
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public decimal Price { get; set; }
    /// <summary>True when the price is a starting price ("from $X").</summary>
    public bool IsStartingPrice { get; set; }
    public int SortOrder { get; set; }
}

public enum RequestStatus { New, Contacted, Scheduled, Closed }
public enum NotificationStatus { Pending, Sent, Failed, NotConfigured }

public class AppointmentRequest
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Phone { get; set; }
    public required string Email { get; set; }
    public string? Message { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public RequestStatus Status { get; set; } = RequestStatus.New;
    public NotificationStatus EmailStatus { get; set; } = NotificationStatus.Pending;
    public NotificationStatus SmsStatus { get; set; } = NotificationStatus.Pending;
    public int EmailAttempts { get; set; }
    public int SmsAttempts { get; set; }
    public DateTime? LastAttemptUtc { get; set; }
}

public record AppointmentInput(
    [Required, StringLength(100, MinimumLength = 2)] string Name,
    [Required, StringLength(30), RegularExpression(@"^\+?[0-9\s().\-]{7,}$", ErrorMessage = "Enter a valid phone number.")] string Phone,
    [Required, EmailAddress, StringLength(200)] string Email,
    [StringLength(1000)] string? Message);
