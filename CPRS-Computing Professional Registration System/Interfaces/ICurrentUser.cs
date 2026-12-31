namespace CPRS_Computing_Professional_Registration_System.Interfaces;

public interface ICurrentUser
{
    string? UserId { get; }
}

public sealed class AuthenticatedCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public string? UserId =>
        httpContextAccessor.HttpContext?.Session.GetString("CPRS.UserId");
}