using Microsoft.EntityFrameworkCore;
using RbacUserManagement.Api.Application;
using RbacUserManagement.Api.Domain;
using RbacUserManagement.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<RbacDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Rbac") ?? "Data Source=rbac.db"));
builder.Services.AddScoped<PermissionService>();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<RbacDbContext>();
    await db.Database.EnsureCreatedAsync();
}

app.MapGet("/", () => Results.Ok(new { name = "RBAC User Management API", status = "running" }));

static int? ActorId(HttpRequest request) => int.TryParse(request.Headers["X-Demo-UserId"], out var id) ? id : null;
static async Task<IResult?> Demand(HttpRequest request, PermissionService permissions, string permission, CancellationToken ct)
{
    var actorId = ActorId(request);
    if (actorId is null) return Results.Unauthorized();
    return await permissions.HasPermissionAsync(actorId.Value, permission, ct) ? null : Results.Forbid();
}

var users = app.MapGroup("/api/users");
users.MapGet("/", async (HttpRequest request, RbacDbContext db, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(request, permissions, "users.read", ct);
    return denied ?? Results.Ok(await db.Users.Select(u => new { u.Id, u.UserName, u.Email, u.IsActive }).ToListAsync(ct));
});
users.MapPost("/", async (CreateUser body, HttpRequest request, RbacDbContext db, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(request, permissions, "users.create", ct);
    if (denied is not null) return denied;
    if (string.IsNullOrWhiteSpace(body.UserName) || string.IsNullOrWhiteSpace(body.Email)) return Results.BadRequest(new { message = "نام کاربری و ایمیل الزامی است." });
    var user = new User { UserName = body.UserName.Trim(), Email = body.Email.Trim() };
    db.Users.Add(user);
    try { await db.SaveChangesAsync(ct); }
    catch (DbUpdateException) { return Results.Conflict(new { message = "نام کاربری یا ایمیل تکراری است." }); }
    return Results.Created($"/api/users/{user.Id}", new { user.Id, user.UserName, user.Email, user.IsActive });
});
users.MapPut("/{id:int}", async (int id, UpdateUser body, HttpRequest request, RbacDbContext db, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(request, permissions, "users.update", ct);
    if (denied is not null) return denied;
    var user = await db.Users.FindAsync([id], ct);
    if (user is null) return Results.NotFound();
    if (!string.IsNullOrWhiteSpace(body.Email)) user.Email = body.Email.Trim();
    if (body.IsActive is not null) user.IsActive = body.IsActive.Value;
    try { await db.SaveChangesAsync(ct); }
    catch (DbUpdateException) { return Results.Conflict(new { message = "ایمیل تکراری است." }); }
    return Results.Ok(new { user.Id, user.UserName, user.Email, user.IsActive });
});
users.MapDelete("/{id:int}", async (int id, HttpRequest request, RbacDbContext db, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(request, permissions, "users.delete", ct);
    if (denied is not null) return denied;
    var user = await db.Users.FindAsync([id], ct);
    if (user is null) return Results.NotFound();
    if (user.Id == ActorId(request)) return Results.BadRequest(new { message = "کاربر نمی‌تواند خودش را حذف کند." });
    db.Users.Remove(user);
    await db.SaveChangesAsync(ct);
    return Results.NoContent();
});
users.MapPut("/{id:int}/roles/{roleId:int}", async (int id, int roleId, HttpRequest request, RbacDbContext db, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(request, permissions, "roles.manage", ct);
    if (denied is not null) return denied;
    if (!await db.Users.AnyAsync(x => x.Id == id, ct) || !await db.Roles.AnyAsync(x => x.Id == roleId, ct)) return Results.NotFound();
    if (!await db.UserRoles.AnyAsync(x => x.UserId == id && x.RoleId == roleId, ct))
    {
        db.UserRoles.Add(new UserRole { UserId = id, RoleId = roleId });
        await db.SaveChangesAsync(ct);
    }
    return Results.NoContent();
});
users.MapDelete("/{id:int}/roles/{roleId:int}", async (int id, int roleId, HttpRequest request, RbacDbContext db, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(request, permissions, "roles.manage", ct);
    if (denied is not null) return denied;
    var link = await db.UserRoles.FindAsync([id, roleId], ct);
    if (link is null) return Results.NotFound();
    db.UserRoles.Remove(link);
    await db.SaveChangesAsync(ct);
    return Results.NoContent();
});

var roles = app.MapGroup("/api/roles");
roles.MapGet("/", async (HttpRequest request, RbacDbContext db, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(request, permissions, "users.read", ct);
    return denied ?? Results.Ok(await db.Roles.Select(r => new { r.Id, r.Name, r.Description, Permissions = r.RolePermissions.Select(p => p.Permission.Name) }).ToListAsync(ct));
});
roles.MapPost("/", async (CreateRole body, HttpRequest request, RbacDbContext db, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(request, permissions, "roles.manage", ct);
    if (denied is not null) return denied;
    if (string.IsNullOrWhiteSpace(body.Name)) return Results.BadRequest(new { message = "نام نقش الزامی است." });
    var role = new Role { Name = body.Name.Trim(), Description = body.Description?.Trim() };
    db.Roles.Add(role);
    try { await db.SaveChangesAsync(ct); }
    catch (DbUpdateException) { return Results.Conflict(new { message = "این نقش قبلاً ثبت شده است." }); }
    return Results.Created($"/api/roles/{role.Id}", new { role.Id, role.Name, role.Description });
});
roles.MapPut("/{id:int}/permissions/{permissionId:int}", async (int id, int permissionId, HttpRequest request, RbacDbContext db, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(request, permissions, "roles.manage", ct);
    if (denied is not null) return denied;
    if (!await db.Roles.AnyAsync(x => x.Id == id, ct) || !await db.Permissions.AnyAsync(x => x.Id == permissionId, ct)) return Results.NotFound();
    if (!await db.RolePermissions.AnyAsync(x => x.RoleId == id && x.PermissionId == permissionId, ct))
    {
        db.RolePermissions.Add(new RolePermission { RoleId = id, PermissionId = permissionId });
        await db.SaveChangesAsync(ct);
    }
    return Results.NoContent();
});

app.MapGet("/api/permissions", async (HttpRequest request, RbacDbContext db, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(request, permissions, "roles.manage", ct);
    return denied ?? Results.Ok(await db.Permissions.Select(p => new { p.Id, p.Name, p.Description }).ToListAsync(ct));
});

app.Run();

public sealed record CreateUser(string UserName, string Email);
public sealed record UpdateUser(string? Email, bool? IsActive);
public sealed record CreateRole(string Name, string? Description);
