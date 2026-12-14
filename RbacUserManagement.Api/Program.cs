using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using RbacUserManagement.Api.Application;
using RbacUserManagement.Api.Domain;
using RbacUserManagement.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<RbacDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Rbac") ?? "Data Source=rbac-identity.db"));
builder.Services.AddIdentityApiEndpoints<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedEmail = false;
    })
    .AddRoles<ApplicationRole>()
    .AddEntityFrameworkStores<RbacDbContext>();
builder.Services.AddAuthorization();
builder.Services.AddScoped<PermissionService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "RBAC User Management API",
        Version = "v1",
        Description = "API مدیریت کاربران، نقش‌ها و مجوزها"
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "Identity access token",
        Description = "توکن ورود Identity را وارد کنید."
    });
    options.OperationFilter<SwaggerAuthorizeOperationFilter>();
});

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "RBAC User Management API v1"));
}

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var db = services.GetRequiredService<RbacDbContext>();
    await db.Database.EnsureCreatedAsync();

    var email = app.Configuration["BootstrapAdmin:Email"];
    var password = app.Configuration["BootstrapAdmin:Password"];
    var userName = email;
    if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password) && !string.IsNullOrWhiteSpace(userName))
    {
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser { UserName = userName, Email = email, EmailConfirmed = true };
            var createResult = await userManager.CreateAsync(admin, password);
            if (!createResult.Succeeded)
                throw new InvalidOperationException($"Bootstrap admin could not be created: {string.Join(", ", createResult.Errors.Select(error => error.Code))}");
        }

        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            var roleResult = await userManager.AddToRoleAsync(admin, "Admin");
            if (!roleResult.Succeeded)
                throw new InvalidOperationException($"Bootstrap admin role could not be assigned: {string.Join(", ", roleResult.Errors.Select(error => error.Code))}");
        }
    }
}

app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/", () => Results.Ok(new { name = "RBAC User Management API", status = "running" }));
app.MapGroup("/auth").MapIdentityApi<ApplicationUser>();

static string? ActorId(ClaimsPrincipal principal) => principal.FindFirstValue(ClaimTypes.NameIdentifier);
static async Task<IResult?> Demand(ClaimsPrincipal principal, PermissionService permissions, string permission, CancellationToken ct)
{
    var actorId = ActorId(principal);
    if (actorId is null) return Results.Unauthorized();
    return await permissions.HasPermissionAsync(actorId, permission, ct) ? null : Results.Forbid();
}

var users = app.MapGroup("/api/users").RequireAuthorization();
users.MapGet("/", async (HttpContext context, RbacDbContext db, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(context.User, permissions, "users.read", ct);
    return denied ?? Results.Ok(await db.Users.Select(user => new { user.Id, user.UserName, user.Email, user.IsActive }).ToListAsync(ct));
});
users.MapPost("/", async (CreateUser body, HttpContext context, UserManager<ApplicationUser> userManager, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(context.User, permissions, "users.create", ct);
    if (denied is not null) return denied;
    var user = new ApplicationUser { UserName = body.Email.Trim(), Email = body.Email.Trim() };
    var result = await userManager.CreateAsync(user, body.Password);
    if (!result.Succeeded) return Results.BadRequest(new { errors = result.Errors.Select(error => new { error.Code, error.Description }) });
    return Results.Created($"/api/users/{user.Id}", new { user.Id, user.UserName, user.Email, user.IsActive });
});
users.MapPut("/{id}", async (string id, UpdateUser body, HttpContext context, UserManager<ApplicationUser> userManager, RbacDbContext db, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(context.User, permissions, "users.update", ct);
    if (denied is not null) return denied;
    var user = await userManager.FindByIdAsync(id);
    if (user is null) return Results.NotFound();
    if (!string.IsNullOrWhiteSpace(body.Email))
    {
        var emailResult = await userManager.SetEmailAsync(user, body.Email.Trim());
        if (!emailResult.Succeeded) return Results.BadRequest(new { errors = emailResult.Errors.Select(error => new { error.Code, error.Description }) });
        var nameResult = await userManager.SetUserNameAsync(user, body.Email.Trim());
        if (!nameResult.Succeeded) return Results.BadRequest(new { errors = nameResult.Errors.Select(error => new { error.Code, error.Description }) });
    }
    if (body.IsActive is not null)
    {
        user.IsActive = body.IsActive.Value;
        await db.SaveChangesAsync(ct);
    }
    return Results.Ok(new { user.Id, user.UserName, user.Email, user.IsActive });
});
users.MapDelete("/{id}", async (string id, HttpContext context, UserManager<ApplicationUser> userManager, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(context.User, permissions, "users.delete", ct);
    if (denied is not null) return denied;
    if (id == ActorId(context.User)) return Results.BadRequest(new { message = "A user cannot delete their own account." });
    var user = await userManager.FindByIdAsync(id);
    if (user is null) return Results.NotFound();
    var result = await userManager.DeleteAsync(user);
    return result.Succeeded ? Results.NoContent() : Results.BadRequest(new { errors = result.Errors.Select(error => new { error.Code, error.Description }) });
});
users.MapPut("/{id}/roles/{roleId}", async (string id, string roleId, HttpContext context, UserManager<ApplicationUser> userManager, RoleManager<ApplicationRole> roleManager, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(context.User, permissions, "roles.manage", ct);
    if (denied is not null) return denied;
    var user = await userManager.FindByIdAsync(id);
    var role = await roleManager.FindByIdAsync(roleId);
    if (user is null || role is null) return Results.NotFound();
    var result = await userManager.AddToRoleAsync(user, role.Name!);
    return result.Succeeded ? Results.NoContent() : Results.Conflict(new { errors = result.Errors.Select(error => new { error.Code, error.Description }) });
});
users.MapDelete("/{id}/roles/{roleId}", async (string id, string roleId, HttpContext context, UserManager<ApplicationUser> userManager, RoleManager<ApplicationRole> roleManager, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(context.User, permissions, "roles.manage", ct);
    if (denied is not null) return denied;
    var user = await userManager.FindByIdAsync(id);
    var role = await roleManager.FindByIdAsync(roleId);
    if (user is null || role is null) return Results.NotFound();
    var result = await userManager.RemoveFromRoleAsync(user, role.Name!);
    return result.Succeeded ? Results.NoContent() : Results.BadRequest(new { errors = result.Errors.Select(error => new { error.Code, error.Description }) });
});

var roles = app.MapGroup("/api/roles").RequireAuthorization();
roles.MapGet("/", async (HttpContext context, RbacDbContext db, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(context.User, permissions, "users.read", ct);
    return denied ?? Results.Ok(await db.Roles.Select(role => new
    {
        role.Id,
        role.Name,
        role.Description,
        Permissions = role.RolePermissions.Select(link => link.Permission.Name)
    }).ToListAsync(ct));
});
roles.MapPost("/", async (CreateRole body, HttpContext context, RoleManager<ApplicationRole> roleManager, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(context.User, permissions, "roles.manage", ct);
    if (denied is not null) return denied;
    var role = new ApplicationRole { Name = body.Name.Trim(), Description = body.Description?.Trim() };
    var result = await roleManager.CreateAsync(role);
    return result.Succeeded
        ? Results.Created($"/api/roles/{role.Id}", new { role.Id, role.Name, role.Description })
        : Results.Conflict(new { errors = result.Errors.Select(error => new { error.Code, error.Description }) });
});
roles.MapPut("/{id}/permissions/{permissionId:int}", async (string id, int permissionId, HttpContext context, RbacDbContext db, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(context.User, permissions, "roles.manage", ct);
    if (denied is not null) return denied;
    if (!await db.Roles.AnyAsync(role => role.Id == id, ct) || !await db.Permissions.AnyAsync(permission => permission.Id == permissionId, ct)) return Results.NotFound();
    if (!await db.RolePermissions.AnyAsync(link => link.RoleId == id && link.PermissionId == permissionId, ct))
    {
        db.RolePermissions.Add(new RolePermission { RoleId = id, PermissionId = permissionId });
        await db.SaveChangesAsync(ct);
    }
    return Results.NoContent();
});

app.MapGet("/api/permissions", async (HttpContext context, RbacDbContext db, PermissionService permissions, CancellationToken ct) =>
{
    var denied = await Demand(context.User, permissions, "roles.manage", ct);
    return denied ?? Results.Ok(await db.Permissions.Select(permission => new { permission.Id, permission.Name, permission.Description }).ToListAsync(ct));
}).RequireAuthorization();

app.Run();

public sealed record CreateUser(string Email, string Password);
public sealed record UpdateUser(string? Email, bool? IsActive);
public sealed record CreateRole(string Name, string? Description);
