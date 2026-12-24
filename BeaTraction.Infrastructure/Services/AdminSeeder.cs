using BeaTraction.Domain.Entities;
using BeaTraction.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace BeaTraction.Infrastructure.Services;

public class AdminSeeder
{
    private const int MinimumPasswordLength = 12;

    private readonly IUserRepository _userRepository;
    private readonly ILogger<AdminSeeder> _logger;

    public AdminSeeder(IUserRepository userRepository, ILogger<AdminSeeder> logger)
    {
        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task SeedAsync(string? email, string? password)
    {
        if (string.IsNullOrEmpty(email) && string.IsNullOrEmpty(password))
        {
            return;
        }

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            throw new InvalidOperationException("ADMIN_EMAIL and ADMIN_PASSWORD must be set together");
        }

        if (password.Length < MinimumPasswordLength)
        {
            throw new InvalidOperationException(
                $"ADMIN_PASSWORD must be at least {MinimumPasswordLength} characters");
        }

        var existingUser = await _userRepository.GetByEmailAsync(email);
        if (existingUser != null)
        {
            // Promoting it would hand admin rights to anyone who signed up with this email first.
            if (existingUser.Role != "admin")
            {
                _logger.LogWarning("ADMIN_EMAIL belongs to a normal user, so no admin was created");
            }

            return;
        }

        await _userRepository.AddAsync(new User
        {
            Id = Guid.NewGuid(),
            Name = "Administrator",
            Email = email,
            Password = BCrypt.Net.BCrypt.HashPassword(password),
            Role = "admin",
            CreatedAt = DateTime.UtcNow,
            RowVersion = 1
        });
    }
}
