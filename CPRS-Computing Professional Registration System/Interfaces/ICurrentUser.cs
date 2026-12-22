using System.Security.Claims;

namespace CPRS_Computing_Professional_Registration_System.Interfaces;

public interface ICurrentUser
{
    string? UserId { get; }
}

public sealed class AuthenticatedCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public string? UserId
    {
        get
        {
            var principal = httpContextAccessor.HttpContext?.User;
            if (principal?.Identity?.IsAuthenticated != true)
                return null;
           

            return principal.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? principal.FindFirstValue("sub");
        }
    }
}
