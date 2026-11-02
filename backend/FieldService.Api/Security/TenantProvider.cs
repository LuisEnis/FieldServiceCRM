using FieldService.Domain.Abstractions;

namespace FieldService.Api.Security;

public class TenantProvider : ITenantProvider
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public TenantProvider(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public int? CompanyId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User.FindFirst("company_id")?.Value;
            return int.TryParse(value, out var id) ? id : null;
        }
    }
}