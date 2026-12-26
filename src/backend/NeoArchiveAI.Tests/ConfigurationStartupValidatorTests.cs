using Microsoft.Extensions.Configuration;
using NeoArchiveAI.Api;

namespace NeoArchiveAI.Tests;

public sealed class ConfigurationStartupValidatorTests
{
    private const string TestJwtKey = "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx";
    private const string TestConnectionString = "Host=localhost;Database=test";

    [Fact]
    public void Validate_RejectsMissingJwtSecret()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => ConfigurationStartupValidator.Validate(CreateConfiguration(jwtKey: null)));

        Assert.Contains("Jwt:SecretKey", exception.Message);
    }

    [Fact]
    public void Validate_RejectsJwtSecretShorterThan32Utf8Bytes()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => ConfigurationStartupValidator.Validate(CreateConfiguration(jwtKey: "short")));

        Assert.Contains("32 UTF-8 bytes", exception.Message);
        Assert.DoesNotContain("short", exception.Message);
    }

    [Fact]
    public void Validate_AcceptsJwtSecretWithAtLeast32Utf8Bytes()
    {
        ConfigurationStartupValidator.Validate(CreateConfiguration());
    }

    [Fact]
    public void Validate_RejectsMissingConnectionString()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => ConfigurationStartupValidator.Validate(
                CreateConfiguration(connectionString: null)));

        Assert.Contains("ConnectionStrings:DefaultConnection", exception.Message);
    }

    [Fact]
    public void Validate_RejectsMissingOpenAiKeyWhenAiIsEnabled()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => ConfigurationStartupValidator.Validate(CreateConfiguration(aiKey: null)));

        Assert.Contains("Ai:ApiKey", exception.Message);
    }

    [Fact]
    public void Validate_AcceptsCompleteConfiguration()
    {
        ConfigurationStartupValidator.Validate(CreateConfiguration());
    }

    private static IConfiguration CreateConfiguration(
        string? jwtKey = TestJwtKey,
        string? connectionString = TestConnectionString,
        string? aiKey = "configured-test-value")
    {
        var settings = new Dictionary<string, string?>
        {
            ["Jwt:SecretKey"] = jwtKey,
            ["ConnectionStrings:DefaultConnection"] = connectionString,
            ["Ai:ApiKey"] = aiKey
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
    }
}
