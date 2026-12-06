using FieldService.Domain.Abstractions;
using FieldService.Domain.Common;
using FieldService.Domain.Entities;
using FieldService.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FieldService.Infrastructure.Persistence;

public class AppDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, int>
{
    private readonly ITenantProvider _tenant;

    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantProvider tenant)
        : base(options)
    {
        _tenant = tenant;
    }

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<ServiceTask> ServiceTasks => Set<ServiceTask>();
    public DbSet<TaskNote> TaskNotes => Set<TaskNote>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    // No tenant resolved => 0 => matches no rows (fails closed)
    private int CurrentCompanyId => _tenant.CompanyId ?? 0;

    // Applies to every DateTime and DateTime? property in the model.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Company>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();

            // Only one company can be the platform company.
            e.HasIndex(x => x.IsPlatform).IsUnique().HasFilter("[IsPlatform] = 1");
        });

        // Users have no tenant filter on purpose: login must find a user before a tenant is known.
        // Any "list my workers" query must filter by CompanyId explicitly.
        b.Entity<ApplicationUser>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(150).IsRequired();
            e.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.CompanyId);
        });

        b.Entity<Customer>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.Phone).HasMaxLength(50).IsRequired();
            e.Property(x => x.Address).HasMaxLength(300).IsRequired();
            e.Property(x => x.City).HasMaxLength(100);
            e.Property(x => x.Notes).HasMaxLength(2000);

            e.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.CompanyId, x.Name });
            e.HasQueryFilter(x => x.CompanyId == CurrentCompanyId);
        });

        b.Entity<ServiceTask>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Description).HasMaxLength(4000);
            e.Property(x => x.SiteAddress).HasMaxLength(300);

            e.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Customer).WithMany(c => c.Tasks).HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.AssignedWorkerId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(x => new { x.CompanyId, x.Status, x.DueDateUtc });
            e.HasIndex(x => new { x.CompanyId, x.AssignedWorkerId });
            e.HasQueryFilter(x => x.CompanyId == CurrentCompanyId);
        });

        b.Entity<TaskNote>(e =>
        {
            e.Property(x => x.Text).HasMaxLength(2000).IsRequired();

            e.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Task).WithMany(t => t.Notes).HasForeignKey(x => x.TaskId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(x => x.TaskId);
            e.HasQueryFilter(x => x.CompanyId == CurrentCompanyId);
        });

        b.Entity<RefreshToken>(e =>
        {
            e.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            e.Property(x => x.ReplacedByTokenHash).HasMaxLength(64);

            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasIndex(x => x.UserId);
        });
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Stamp the current company on new records so it can't be forgotten
        foreach (var entry in ChangeTracker.Entries<TenantEntity>()
                     .Where(e => e.State == EntityState.Added))
        {
            if (entry.Entity.CompanyId == 0)
                entry.Entity.CompanyId = CurrentCompanyId;
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}