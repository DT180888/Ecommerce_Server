using Microsoft.AspNetCore.Authorization;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace ECommerce_API.Common.Security;

public class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        // 1. Kiểm tra xem User đã đăng nhập chưa
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return Task.CompletedTask;
        }

        // 2. Nếu User có vai trò Admin, tự động cho phép truy cập (Superuser bypass)
        if (context.User.IsInRole("Admin"))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        // 3. Tìm tất cả các claims có Type là "permission" (hoặc từ static class Permissions.ClaimType)
        var permissions = context.User.Claims
            .Where(c => c.Type == Permissions.ClaimType)
            .Select(c => c.Value);

        // 4. Nếu chứa permission mong muốn, cho phép truy cập
        if (permissions.Contains(requirement.Permission))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
