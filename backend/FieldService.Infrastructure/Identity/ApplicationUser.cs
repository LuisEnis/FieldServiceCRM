using Microsoft.AspNetCore.Identity;

namespace FieldService.Infrastructure.Identity;

public class ApplicationUser : IdentityUser<int>
{
    public int CompanyId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}