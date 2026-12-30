using System.ComponentModel.DataAnnotations;

namespace VetClinic.Api.Auth;

public static class Roles
{
    /// <summary>Everything, including deleting requests and managing users.</summary>
    public const string Admin = "Admin";
    /// <summary>Views requests, updates their status and resends alerts.</summary>
    public const string Staff = "Staff";
}

public class User
{
    public int Id { get; set; }
    public required string Username { get; set; }
    public string PasswordHash { get; set; } = "";
    public required string Role { get; set; }
}

/// <summary>One signed-in browser. Only a hash of the token is stored.</summary>
public class RefreshToken
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public required string TokenHash { get; set; }
    public DateTime ExpiresUtc { get; set; }
}

public record LoginInput(
    [Required, StringLength(50)] string Username,
    [Required, StringLength(200)] string Password);

public record NewUserInput(
    [Required, StringLength(50, MinimumLength = 3), RegularExpression(@"^[A-Za-z0-9._\-]+$", ErrorMessage = "Use letters, numbers, dots, dashes or underscores.")] string Username,
    [Required, StringLength(200, MinimumLength = 10)] string Password,
    [Required, AllowedValues(Roles.Admin, Roles.Staff)] string Role);
