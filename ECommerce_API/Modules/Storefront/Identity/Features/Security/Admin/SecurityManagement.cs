using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Identity.Features.Security;

public static class SecurityManagement
{
    // Requests & Commands
    public record CreateRoleRequest(string RoleName);
    public record UpdateRolePermissionsRequest(List<string> Permissions);
    public record UpdateUserPermissionsRequest(List<string> Permissions);

    public record GetRolesQuery : IRequest<List<string>>;
    public record CreateRoleCommand(string RoleName) : IRequest<IdentityResult>;
    public record DeleteRoleCommand(string RoleName) : IRequest<IdentityResult>;
    public record GetRolePermissionsQuery(string RoleName) : IRequest<List<string>>;
    public record UpdateRolePermissionsCommand(string RoleName, List<string> Permissions) : IRequest<IdentityResult>;
    public record GetUserPermissionsQuery(string UserId) : IRequest<List<string>>;
    public record UpdateUserPermissionsCommand(string UserId, List<string> Permissions) : IRequest<IdentityResult>;

    // Handlers
    internal class Handlers(
        RoleManager<IdentityRole> roleManager,
        UserManager<IdentityUser> userManager) :
        IRequestHandler<GetRolesQuery, List<string>>,
        IRequestHandler<CreateRoleCommand, IdentityResult>,
        IRequestHandler<DeleteRoleCommand, IdentityResult>,
        IRequestHandler<GetRolePermissionsQuery, List<string>>,
        IRequestHandler<UpdateRolePermissionsCommand, IdentityResult>,
        IRequestHandler<GetUserPermissionsQuery, List<string>>,
        IRequestHandler<UpdateUserPermissionsCommand, IdentityResult>
    {
        public async Task<List<string>> Handle(GetRolesQuery request, CancellationToken ct)
        {
            return await roleManager.Roles.Select(r => r.Name!).ToListAsync(ct);
        }

        public async Task<IdentityResult> Handle(CreateRoleCommand request, CancellationToken ct)
        {
            if (await roleManager.RoleExistsAsync(request.RoleName))
            {
                return IdentityResult.Failed(new IdentityError { Description = $"Role {request.RoleName} already exists." });
            }
            return await roleManager.CreateAsync(new IdentityRole(request.RoleName));
        }

        public async Task<IdentityResult> Handle(DeleteRoleCommand request, CancellationToken ct)
        {
            if (request.RoleName == "Admin" || request.RoleName == "Customer")
            {
                return IdentityResult.Failed(new IdentityError { Description = $"Cannot delete the core system role: {request.RoleName}." });
            }

            var role = await roleManager.FindByNameAsync(request.RoleName);
            if (role == null)
            {
                return IdentityResult.Failed(new IdentityError { Description = "Role not found." });
            }
            return await roleManager.DeleteAsync(role);
        }

        public async Task<List<string>> Handle(GetRolePermissionsQuery request, CancellationToken ct)
        {
            var role = await roleManager.FindByNameAsync(request.RoleName);
            if (role == null) return new List<string>();

            var claims = await roleManager.GetClaimsAsync(role);
            return claims
                .Where(c => c.Type == Permissions.ClaimType)
                .Select(c => c.Value)
                .ToList();
        }

        public async Task<IdentityResult> Handle(UpdateRolePermissionsCommand request, CancellationToken ct)
        {
            if (request.RoleName == "Admin" || request.RoleName == "Customer")
            {
                return IdentityResult.Failed(new IdentityError { Description = $"Cannot modify permissions of the core system role: {request.RoleName}." });
            }

            var role = await roleManager.FindByNameAsync(request.RoleName);
            if (role == null)
            {
                return IdentityResult.Failed(new IdentityError { Description = "Role not found." });
            }

            var currentClaims = await roleManager.GetClaimsAsync(role);
            var permissionClaims = currentClaims.Where(c => c.Type == Permissions.ClaimType);

            foreach (var claim in permissionClaims)
            {
                await roleManager.RemoveClaimAsync(role, claim);
            }

            foreach (var perm in request.Permissions)
            {
                await roleManager.AddClaimAsync(role, new Claim(Permissions.ClaimType, perm));
            }

            return IdentityResult.Success;
        }

        public async Task<List<string>> Handle(GetUserPermissionsQuery request, CancellationToken ct)
        {
            var user = await userManager.FindByIdAsync(request.UserId);
            if (user == null) return new List<string>();

            var claims = await userManager.GetClaimsAsync(user);
            return claims
                .Where(c => c.Type == Permissions.ClaimType)
                .Select(c => c.Value)
                .ToList();
        }

        public async Task<IdentityResult> Handle(UpdateUserPermissionsCommand request, CancellationToken ct)
        {
            var user = await userManager.FindByIdAsync(request.UserId);
            if (user == null)
            {
                return IdentityResult.Failed(new IdentityError { Description = "User not found." });
            }

            var currentClaims = await userManager.GetClaimsAsync(user);
            var permissionClaims = currentClaims.Where(c => c.Type == Permissions.ClaimType);

            foreach (var claim in permissionClaims)
            {
                await userManager.RemoveClaimAsync(user, claim);
            }

            foreach (var perm in request.Permissions)
            {
                await userManager.AddClaimAsync(user, new Claim(Permissions.ClaimType, perm));
            }

            return IdentityResult.Success;
        }
    }

    // Endpoints mapping
    public class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("api/v1/admin/security")
                .WithTags("AdminSecurity");

            group.MapGet("roles", async (ISender sender) =>
            {
                var result = await sender.Send(new GetRolesQuery());
                return Results.Ok(ApiResponse.Success(result));
            })
            .RequireAnyPermission(Permissions.Roles.View, Permissions.Users.ManageRoles);

            group.MapPost("roles", async (CreateRoleRequest req, ISender sender) =>
            {
                var result = await sender.Send(new CreateRoleCommand(req.RoleName));
                return result.Succeeded ? Results.Ok(ApiResponse.Success()) : Results.BadRequest(ApiResponse.Fail("Lỗi dữ liệu", result.Errors));
            })
            .RequireAuthorization(Permissions.Roles.Create);

            group.MapDelete("roles/{roleName}", async (string roleName, ISender sender) =>
            {
                var result = await sender.Send(new DeleteRoleCommand(roleName));
                return result.Succeeded ? Results.Ok(ApiResponse.Success()) : Results.BadRequest(ApiResponse.Fail("Lỗi dữ liệu", result.Errors));
            })
            .RequireAuthorization(Permissions.Roles.Delete);

            group.MapGet("roles/{roleName}/permissions", async (string roleName, ISender sender) =>
            {
                var result = await sender.Send(new GetRolePermissionsQuery(roleName));
                return Results.Ok(ApiResponse.Success(result));
            })
            .RequireAuthorization(Permissions.Roles.View);

            group.MapPut("roles/{roleName}/permissions", async (string roleName, UpdateRolePermissionsRequest req, ISender sender) =>
            {
                var result = await sender.Send(new UpdateRolePermissionsCommand(roleName, req.Permissions));
                return result.Succeeded ? Results.Ok(ApiResponse.Success()) : Results.BadRequest(ApiResponse.Fail("Lỗi dữ liệu", result.Errors));
            })
            .RequireAuthorization(Permissions.Roles.Edit);

            group.MapGet("permissions", () =>
            {
                var result = Permissions.GetAllPermissions();
                return Results.Ok(ApiResponse.Success(result));
            })
            .RequireAnyPermission(Permissions.Roles.View, Permissions.Users.ManageRoles);

            group.MapGet("users/{userId}/permissions", async (string userId, ISender sender) =>
            {
                var result = await sender.Send(new GetUserPermissionsQuery(userId));
                return Results.Ok(ApiResponse.Success(result));
            })
            .RequireAnyPermission(Permissions.Users.ManageRoles, Permissions.Roles.View);

            group.MapPut("users/{userId}/permissions", async (string userId, UpdateUserPermissionsRequest req, ISender sender) =>
            {
                var result = await sender.Send(new UpdateUserPermissionsCommand(userId, req.Permissions));
                return result.Succeeded ? Results.Ok(ApiResponse.Success()) : Results.BadRequest(ApiResponse.Fail("Lỗi dữ liệu", result.Errors));
            })
            .RequireAuthorization(Permissions.Users.ManageRoles);

        }
    }
}
