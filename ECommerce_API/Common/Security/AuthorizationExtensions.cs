using System.Linq;
using Microsoft.AspNetCore.Builder;

namespace ECommerce_API.Common.Security;

public static class AuthorizationExtensions
{
    public static TBuilder RequireAnyPermission<TBuilder>(
        this TBuilder builder,
        params string[] permissions)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.RequireAuthorization(policy => policy.RequireAssertion(ctx =>
            ctx.User.Identity?.IsAuthenticated == true &&
            (ctx.User.IsInRole("Admin") ||
             permissions.Any(p => ctx.User.HasClaim(Permissions.ClaimType, p)))));
    }
}
