using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RbacUserManagement.Api.Domain;

namespace RbacUserManagement.Api.Infrastructure;

public sealed class RbacDbContext(DbContextOptions<RbacDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, string>(options)
{
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Permission>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<RolePermission>().HasKey(x => new { x.RoleId, x.PermissionId });
        modelBuilder.Entity<RolePermission>().HasOne(x => x.Role).WithMany(x => x.RolePermissions).HasForeignKey(x => x.RoleId);
        modelBuilder.Entity<RolePermission>().HasOne(x => x.Permission).WithMany(x => x.RolePermissions).HasForeignKey(x => x.PermissionId);

        var permissions = new[] { "users.read", "users.create", "users.update", "users.delete", "roles.manage" };
        modelBuilder.Entity<Permission>().HasData(permissions.Select((name, index) => new Permission
        {
            Id = index + 1, Name = name, Description = $"Permission: {name}"
        }));
        modelBuilder.Entity<ApplicationRole>().HasData(new ApplicationRole
        {
            Id = "admin-role", Name = "Admin", NormalizedName = "ADMIN", Description = "Manage users and permissions"
        });
        modelBuilder.Entity<RolePermission>().HasData(permissions.Select((_, index) => new RolePermission
        {
            RoleId = "admin-role", PermissionId = index + 1
        }));
    }
}
