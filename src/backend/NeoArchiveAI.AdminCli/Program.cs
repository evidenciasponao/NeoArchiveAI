using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using Npgsql;
using NeoArchiveAI.AdminCli;
using NeoArchiveAI.Application.DependencyInjection;
using NeoArchiveAI.Application.Exceptions;
using NeoArchiveAI.Application.Users.Commands.BootstrapAdmin;
using NeoArchiveAI.Application.Users.Commands.PromoteUserToAdmin;
using NeoArchiveAI.Infrastructure.DependencyInjection;
using NeoArchiveAI.Infrastructure.Persistence.Contexts;

return await AdminCommand.RunAsync(args);

internal static class AdminCommand
{
    public static async Task<int> RunAsync(string[] args)
    {
        ILogger? logger = null;

        if (args.Length == 1 && args[0] is "--help" or "-h")
        {
            PrintUsage();
            return 0;
        }

        var isBootstrap = args.Length == 1 && args[0] == "bootstrap-admin";
        var isMigrate = args.Length == 1 && args[0] == "migrate";
        var isPromote = TryReadEmail(args, out var email);
        if (!isBootstrap && !isMigrate && !isPromote)
        {
            PrintUsage();
            return 2;
        }

        try
        {
            var builder = Host.CreateApplicationBuilder(
                new HostApplicationBuilderSettings
                {
                    Args = [],
                    ContentRootPath = AppContext.BaseDirectory
                });

            builder.Configuration.AddUserSecrets<Program>(optional: true);

            if (string.IsNullOrWhiteSpace(
                    builder.Configuration.GetConnectionString("DefaultConnection")))
            {
                Console.Error.WriteLine(
                    "ConnectionStrings:DefaultConnection is not configured.");
                return 2;
            }

            builder.Services.AddApplication();
            builder.Services.AddInfrastructure(builder.Configuration);

            using var host = builder.Build();
            logger = host.Services.GetRequiredService<ILoggerFactory>()
                .CreateLogger("AdminCli");
            using var scope = host.Services.CreateScope();

            if (isMigrate)
            {
                await scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>()
                    .Database
                    .MigrateAsync();

                logger.LogInformation("Database migrations were applied successfully.");
                Console.WriteLine("Database migrations applied successfully.");
                return 0;
            }

            if (isBootstrap)
            {
                if (Console.IsInputRedirected)
                {
                    Console.Error.WriteLine(
                        "bootstrap-admin requires an interactive terminal so the password can be entered without echo.");
                    return 2;
                }

                var firstName = ReadRequiredLine("First name: ");
                var lastName = ReadRequiredLine("Last name: ");
                var bootstrapEmail = ReadRequiredLine("Email: ");
                var password = HiddenPasswordPrompt.Read("Password: ");
                var confirmation = HiddenPasswordPrompt.Read("Confirm password: ");

                if (!PasswordsMatch(password, confirmation))
                {
                    Console.Error.WriteLine("Passwords do not match.");
                    return 2;
                }

                await scope.ServiceProvider
                    .GetRequiredService<BootstrapAdminHandler>()
                    .Handle(
                        new BootstrapAdminCommand(
                            firstName,
                            lastName,
                            bootstrapEmail,
                            password),
                        CancellationToken.None);

                logger.LogInformation("The initial administrator account was created.");
                Console.WriteLine("Initial administrator created.");
                return 0;
            }

            var handler = scope.ServiceProvider.GetRequiredService<PromoteUserToAdminHandler>();

            var result = await handler.Handle(
                new PromoteUserToAdminCommand(email),
                CancellationToken.None);

            if (result == PromoteUserToAdminResult.Promoted)
            {
                logger.LogInformation("An account was promoted to ADMIN.");

                Console.WriteLine("Account promoted to ADMIN.");
            }
            else
            {
                Console.WriteLine("Account is already ADMIN; no changes made.");
            }

            return 0;
        }
        catch (NotFoundException exception)
        {
            Console.Error.WriteLine(exception.Message);
            return 3;
        }
        catch (ConflictException exception)
        {
            Console.Error.WriteLine(exception.Message);
            return 4;
        }
        catch (ValidationException)
        {
            Console.Error.WriteLine(
                isBootstrap
                    ? "The supplied name, email, or password did not meet validation requirements."
                    : "A valid email address is required.");
            return 2;
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            var message = isMigrate
                ? "Database migration failed because of a serialization conflict. Re-run migrate after checking database activity."
                : isBootstrap
                    ? "A concurrent administrator initialization was detected. Re-run the command to check the current state."
                    : "A concurrent promotion was detected. Re-run the command to check the current state.";
            Console.Error.WriteLine(message);
            return 4;
        }
        catch (Exception exception)
        {
            logger?.LogError(
                "Admin command failed unexpectedly. ExceptionType: {ExceptionType}; HResult: {HResult}",
                exception.GetType().FullName,
                exception.HResult);
            var message = isMigrate
                ? $"Database migration failed ({exception.GetType().Name}). Verify the connection string and PostgreSQL availability, then inspect the AdminCli logs."
                : isBootstrap
                    ? "Administrator initialization failed due to an unexpected error."
                    : "Promotion failed due to an unexpected error.";
            Console.Error.WriteLine(message);
            return 1;
        }
    }

    private static bool TryReadEmail(string[] args, out string email)
    {
        email = string.Empty;

        if (args.Length != 3 ||
            args[0] != "promote-admin" ||
            args[1] != "--email" ||
            string.IsNullOrWhiteSpace(args[2]))
        {
            return false;
        }

        email = args[2];
        return true;
    }

    private static string ReadRequiredLine(string prompt)
    {
        Console.Write(prompt);
        return Console.ReadLine() ?? string.Empty;
    }

    private static bool PasswordsMatch(string password, string confirmation)
    {
        var passwordBytes = Encoding.UTF8.GetBytes(password);
        var confirmationBytes = Encoding.UTF8.GetBytes(confirmation);

        try
        {
            return CryptographicOperations.FixedTimeEquals(
                passwordBytes,
                confirmationBytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordBytes);
            CryptographicOperations.ZeroMemory(confirmationBytes);
        }
    }

    private static bool IsSerializationFailure(Exception exception)
    {
        if (exception is PostgresException postgresException &&
            postgresException.SqlState == "40001")
        {
            return true;
        }

        return exception.InnerException is not null &&
               IsSerializationFailure(exception.InnerException);
    }

    private static void PrintUsage()
    {
        Console.Error.WriteLine(
            "Usage: dotnet run --project src/backend/NeoArchiveAI.AdminCli -- migrate");
        Console.Error.WriteLine(
            "Usage: dotnet run --project src/backend/NeoArchiveAI.AdminCli -- promote-admin --email account@example.com");
        Console.Error.WriteLine(
            "       dotnet run --project src/backend/NeoArchiveAI.AdminCli -- bootstrap-admin");
        Console.Error.WriteLine(
            "       dotnet run --project src/backend/NeoArchiveAI.AdminCli -- --help");
    }
}
