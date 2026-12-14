using Microsoft.EntityFrameworkCore;
using RbacUserManagement.Api.Domain;

namespace RbacUserManagement.Api.Infrastructure;

public sealed class RbacDbContext(DbContextOptions<RbacDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasIndex(x => x.UserName).IsUnique();
        modelBuilder.Entity<User>().HasIndex(x => x.Email).IsUnique();
        modelBuilder.Entity<Role>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<Permission>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<UserRole>().HasKey(x => new { x.UserId, x.RoleId });
        modelBuilder.Entity<RolePermission>().HasKey(x => new { x.RoleId, x.PermissionId });
        modelBuilder.Entity<UserRole>().HasOne(x => x.User).WithMany(x => x.UserRoles).HasForeignKey(x => x.UserId);
        modelBuilder.Entity<UserRole>().HasOne(x => x.Role).WithMany(x => x.UserRoles).HasForeignKey(x => x.RoleId);
        modelBuilder.Entity<RolePermission>().HasOne(x => x.Role).WithMany(x => x.RolePermissions).HasForeignKey(x => x.RoleId);
        modelBuilder.Entity<RolePermission>().HasOne(x => x.Permission).WithMany(x => x.RolePermissions).HasForeignKey(x => x.PermissionId);

        var permissions = new[] { "users.read", "users.create", "users.update", "users.delete", "roles.manage" };
        modelBuilder.Entity<Permission>().HasData(permissions.Select((name, index) => new Permission
        {
            Id = index + 1, Name = name, Description = $"اجازهٔ {name}"
        }));
        modelBuilder.Entity<Role>().HasData(new Role { Id = 1, Name = "Admin", Description = "مدیریت همهٔ کاربران و نقش‌ها" });
        modelBuilder.Entity<User>().HasData(new User { Id = 1, UserName = "admin", Email = "admin@example.com", IsActive = true });
        modelBuilder.Entity<UserRole>().HasData(new UserRole { UserId = 1, RoleId = 1 });
        modelBuilder.Entity<RolePermission>().HasData(permissions.Select((_, index) => new RolePermission
        {
            RoleId = 1, PermissionId = index + 1
        }));
    }
}
