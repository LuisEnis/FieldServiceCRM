using FieldService.Domain.Common;
using FieldService.Domain.Entities;
using FieldService.Domain.Enums;
using FieldService.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FieldService.Infrastructure.Identity;

public static class IdentitySeeder
{
    // Safe to run on every start: it only creates what is missing, and never overwrites anything.
    public static async Task SeedAsync(IServiceProvider services, AdminSeedOptions admin)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeeder");

        await SeedRolesAsync(scope.ServiceProvider);
        await SeedAdminAsync(scope.ServiceProvider, admin, logger);
    }

    private static async Task SeedRolesAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();

        foreach (var roleName in new[] { Roles.Admin, Roles.Manager, Roles.Coordinator, Roles.Worker })
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new ApplicationRole(roleName));
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Could not create role '{roleName}': {errors}");
            }
        }
    }

    private static async Task SeedAdminAsync(IServiceProvider services, AdminSeedOptions admin, ILogger logger)
    {
        if (string.IsNullOrWhiteSpace(admin.Email) || string.IsNullOrWhiteSpace(admin.Password))
        {
            logger.LogWarning("No admin account was created. Set Admin:Email and Admin:Password to create one.");
            return;
        }

        var db = services.GetRequiredService<AppDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        var platform = await db.Companies.FirstOrDefaultAsync(c => c.IsPlatform);
        if (platform is null)
        {
            platform = new Company
            {
                Name = "Platform",
                Plan = PlanType.Team,
                IsActive = true,
                IsPlatform = true
            };

            db.Companies.Add(platform);
            await db.SaveChangesAsync();
        }

        var email = admin.Email.Trim();

        // An existing account is never touched, so changing the configured password later does not reset it.
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = admin.FullName.Trim(),
            CompanyId = platform.Id,
            IsActive = true
        };

        var created = await userManager.CreateAsync(user, admin.Password);
        if (!created.Succeeded)
        {
            logger.LogError(
                "The admin account could not be created: {Errors}",
                string.Join(", ", created.Errors.Select(e => e.Description)));
            return;
        }

        var inRole = await userManager.AddToRoleAsync(user, Roles.Admin);
        if (!inRole.Succeeded)
        {
            logger.LogError(
                "The admin account was created but could not get the Admin role: {Errors}",
                string.Join(", ", inRole.Errors.Select(e => e.Description)));
        }
    }
}