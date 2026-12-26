using System.Security.Claims;
using NeoArchiveAI.Application.Documents;

namespace NeoArchiveAI.Api.Security;

public static class ClaimsPrincipalExtensions
{
    public static bool TryGetUserId(this ClaimsPrincipal principal, out Guid userId)
    {
        userId = Guid.Empty;
        return principal.Identity?.IsAuthenticated == true &&
               Guid.TryParse(
                   principal.FindFirstValue(ClaimTypes.NameIdentifier),
                   out userId);
    }

    public static bool TryGetDocumentActor(
        this ClaimsPrincipal principal,
        out DocumentActor actor)
    {
        if (principal.TryGetUserId(out var userId))
        {
            actor = new DocumentActor(userId, principal.IsInRole("ADMIN"));
            return true;
        }

        actor = default!;
        return false;
    }
}
