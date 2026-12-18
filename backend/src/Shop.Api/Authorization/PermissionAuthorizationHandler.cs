using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.Authorization;

/// <summary>Resolves a permission from role_permissions for the signed-in user.</summary>
public sealed class PermissionAuthorizationHandler(ShopDbContext dbContext)
    : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        var rawUserId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? context.User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!Guid.TryParse(rawUserId, out var userId))
        {
            return;
        }

        var granted = await (
                from userRole in dbContext.UserRoles
                join rolePermission in dbContext.RolePermissions on userRole.RoleId equals rolePermission.RoleId
                where userRole.UserId == userId && rolePermission.Permission == requirement.Permission
                select rolePermission.Permission)
            .AnyAsync();

        if (granted)
        {
            context.Succeed(requirement);
        }
    }
}
