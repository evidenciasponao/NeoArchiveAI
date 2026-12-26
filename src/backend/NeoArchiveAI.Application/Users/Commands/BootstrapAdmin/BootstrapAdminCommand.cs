namespace NeoArchiveAI.Application.Users.Commands.BootstrapAdmin;

public sealed record BootstrapAdminCommand(
    string FirstName,
    string LastName,
    string Email,
    string Password);
