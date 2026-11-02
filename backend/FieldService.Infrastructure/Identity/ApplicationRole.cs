using Microsoft.AspNetCore.Identity;

namespace FieldService.Infrastructure.Identity;

public class ApplicationRole : IdentityRole<int>
{
    public ApplicationRole() { }

    public ApplicationRole(string name) : base(name) { }
}