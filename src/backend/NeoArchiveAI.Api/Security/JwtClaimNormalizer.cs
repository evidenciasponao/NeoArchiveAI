using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace NeoArchiveAI.Api.Security;

public static class JwtClaimNormalizer
{
    public static bool EnsureNameIdentifier(ClaimsPrincipal principal)
    {
        var identity = principal.Identities
            .FirstOrDefault(candidate => candidate.IsAuthenticated);
        var subject = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ??
                      principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (identity is null || !Guid.TryParse(subject, out var userId))
        {
            return false;
        }

        foreach (var existingClaim in identity
                     .FindAll(ClaimTypes.NameIdentifier)
                     .ToArray())
        {
            identity.RemoveClaim(existingClaim);
        }

        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, userId.ToString()));
        return true;
    }
}
