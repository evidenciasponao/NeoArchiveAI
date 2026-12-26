using System.Text;

namespace NeoArchiveAI.Api;

public static class ConfigurationStartupValidator
{
    private const int MinimumJwtKeyBytes = 32;

    public static void Validate(IConfiguration configuration)
    {
        var jwtSecretKey = configuration["Jwt:SecretKey"];
        if (string.IsNullOrWhiteSpace(jwtSecretKey))
        {
            throw new InvalidOperationException(
                "Required configuration 'Jwt:SecretKey' is missing or empty.");
        }

        if (Encoding.UTF8.GetByteCount(jwtSecretKey) < MinimumJwtKeyBytes)
        {
            throw new InvalidOperationException(
                "Configuration 'Jwt:SecretKey' must contain at least 32 UTF-8 bytes for HS256.");
        }

        if (string.IsNullOrWhiteSpace(
                configuration.GetConnectionString("DefaultConnection")))
        {
            throw new InvalidOperationException(
                "Required configuration 'ConnectionStrings:DefaultConnection' is missing or empty.");
        }

        if (string.IsNullOrWhiteSpace(configuration["Ai:ApiKey"]))
        {
            throw new InvalidOperationException(
                "Required configuration 'Ai:ApiKey' is missing or empty while AI functionality is enabled.");
        }
    }
}
