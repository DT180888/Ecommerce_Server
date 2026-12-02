using Microsoft.AspNetCore.Identity;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace ECommerce_API.Common.Security;

public static class IdentityExtensions
{
    public static async Task<List<Claim>> GetAllUserClaimsAsync(
        this UserManager<IdentityUser> userManager,
        IdentityUser user,
        RoleManager<IdentityRole> roleManager)
    {
        var claims = new List<Claim>();

        // 1. Lấy các claims gán trực tiếp cho User
        var userClaims = await userManager.GetClaimsAsync(user);
        claims.AddRange(userClaims);

        // 2. Lấy các claims từ các Roles của User
        var roles = await userManager.GetRolesAsync(user);
        foreach (var roleName in roles)
        {
            var roleEntity = await roleManager.FindByNameAsync(roleName);
            if (roleEntity != null)
            {
                var roleClaims = await roleManager.GetClaimsAsync(roleEntity);
                claims.AddRange(roleClaims);
            }
        }

        // Loại bỏ trùng lặp claim dựa trên Type và Value
        return claims
            .GroupBy(c => new { c.Type, c.Value })
            .Select(g => g.First())
            .ToList();
    }
}
