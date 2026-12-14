using Microsoft.EntityFrameworkCore;
using RbacUserManagement.Api.Infrastructure;

namespace RbacUserManagement.Api.Application;

public sealed class PermissionService(RbacDbContext db)
{
    public Task<bool> HasPermissionAsync(int userId, string permission, CancellationToken cancellationToken = default) =>
        db.UserRoles.AnyAsync(ur => ur.UserId == userId && ur.User.IsActive &&
            ur.Role.RolePermissions.Any(rp => rp.Permission.Name == permission), cancellationToken);
}
