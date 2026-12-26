namespace NeoArchiveAI.Application.Authentication.Commands.Login;

public sealed record LoginUserDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    bool IsEmailConfirmed,
    string Role);
