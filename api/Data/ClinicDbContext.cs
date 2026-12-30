using Microsoft.EntityFrameworkCore;
using VetClinic.Api.Auth;
using VetClinic.Api.Models;

namespace VetClinic.Api.Data;

public class ClinicDbContext(DbContextOptions<ClinicDbContext> options) : DbContext(options)
{
    public DbSet<Service> Services => Set<Service>();
    public DbSet<AppointmentRequest> AppointmentRequests => Set<AppointmentRequest>();

    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Service>(e =>
        {
            e.Property(s => s.Name).HasMaxLength(100);
            e.Property(s => s.Description).HasMaxLength(400);
            e.Property(s => s.Price).HasPrecision(10, 2);
            e.HasData(
                Seed(1, "Wellness Exam", "Nose-to-tail checkup with a personalized care plan for every life stage.", 65, false),
                Seed(2, "Vaccinations", "Core and lifestyle vaccines for dogs and cats, tailored to their risk.", 28, true),
                Seed(3, "Dental Cleaning", "Cleaning and polishing under anesthesia with a full oral assessment.", 285, true),
                Seed(4, "Spay & Neuter", "Safe surgery with pre-anesthetic screening and attentive recovery care.", 250, true),
                Seed(5, "Diagnostics & Lab", "In-house bloodwork, urinalysis and digital X-ray for quicker answers.", 95, true),
                Seed(6, "Microchipping", "A permanent ID that helps bring your companion home.", 55, false));
        });

        modelBuilder.Entity<User>(e =>
        {
            e.Property(u => u.Username).HasMaxLength(50);
            e.HasIndex(u => u.Username).IsUnique();
            e.Property(u => u.Role).HasMaxLength(20);
        });

        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.Property(t => t.TokenHash).HasMaxLength(64);
            e.HasIndex(t => t.TokenHash).IsUnique();
        });

        modelBuilder.Entity<AppointmentRequest>(e =>
        {
            e.Property(a => a.Name).HasMaxLength(100);
            e.Property(a => a.Phone).HasMaxLength(30);
            e.Property(a => a.Email).HasMaxLength(200);
            e.Property(a => a.Message).HasMaxLength(1000);
            e.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(a => a.EmailStatus).HasConversion<string>().HasMaxLength(20);
            e.Property(a => a.SmsStatus).HasConversion<string>().HasMaxLength(20);
        });
    }

    private static Service Seed(int id, string name, string description, decimal price, bool from) =>
        new() { Id = id, Name = name, Description = description, Price = price, IsStartingPrice = from, SortOrder = id };
}
