namespace FieldService.Infrastructure.Identity;

// Read from configuration (User Secrets in development, environment variables in production).
public record AdminSeedOptions(string? Email, string? Password, string FullName);