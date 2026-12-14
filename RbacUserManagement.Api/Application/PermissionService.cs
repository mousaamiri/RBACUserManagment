using Microsoft.EntityFrameworkCore;
using RbacUserManagement.Api.Infrastructure;

namespace RbacUserManagement.Api.Application;

public sealed class PermissionService(RbacDbContext db)
{
    public Task<bool> HasPermissionAsync(string userId, string permission, CancellationToken cancellationToken = default) =>
        db.Users.AnyAsync(user => user.Id == userId && user.IsActive &&
            db.UserRoles.Any(userRole => userRole.UserId == user.Id &&
                db.RolePermissions.Any(rolePermission => rolePermission.RoleId == userRole.RoleId &&
                    rolePermission.Permission.Name == permission)), cancellationToken);
}
