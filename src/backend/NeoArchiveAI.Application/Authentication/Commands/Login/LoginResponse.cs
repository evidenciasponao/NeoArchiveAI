namespace NeoArchiveAI.Application.Authentication.Commands.Login;

public sealed record LoginResponse(
    string AccessToken,
    DateTime ExpiresAt,
    LoginUserDto User);
