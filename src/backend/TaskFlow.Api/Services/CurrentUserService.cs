using System.Security.Claims;

namespace TaskFlow.Api.Services;

public interface ICurrentUserService
{
    Guid UserId { get; }
    bool IsSystemAdmin { get; }
}

public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public Guid UserId
    {
        get
        {
            var sub = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
        }
    }

    public bool IsSystemAdmin =>
        httpContextAccessor.HttpContext?.User.FindFirstValue("is_system_admin") == "true";
}
