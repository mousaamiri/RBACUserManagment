using Microsoft.AspNetCore.Identity;

namespace RbacUserManagement.Api.Domain;

public sealed class ApplicationUser : IdentityUser
{
    public bool IsActive { get; set; } = true;
}

public sealed class ApplicationRole : IdentityRole
{
    public string? Description { get; set; }
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}

public sealed class Permission
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}

public sealed class RolePermission
{
    public string RoleId { get; set; } = null!;
    public ApplicationRole Role { get; set; } = null!;
    public int PermissionId { get; set; }
    public Permission Permission { get; set; } = null!;
}
