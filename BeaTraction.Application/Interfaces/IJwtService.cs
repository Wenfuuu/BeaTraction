namespace BeaTraction.Application.Interfaces;

public interface IJwtService
{
    string GenerateToken(Guid userId, string email, string role);
    string? ValidateToken(string token);
}
