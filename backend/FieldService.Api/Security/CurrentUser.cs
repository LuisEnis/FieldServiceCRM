using FieldService.Domain.Abstractions;
using FieldService.Domain.Common;

namespace FieldService.Api.Security;

public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public int? UserId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User.FindFirst("sub")?.Value;
            return int.TryParse(value, out var id) ? id : null;
        }
    }

    // Works because we told JWT authentication that the "role" claim holds the roles.
    public bool IsInRole(string role)
    {
        return _httpContextAccessor.HttpContext?.User.IsInRole(role) ?? false;
    }

    public bool IsManagerOrCoordinator => IsInRole(Roles.Manager) || IsInRole(Roles.Coordinator);
}