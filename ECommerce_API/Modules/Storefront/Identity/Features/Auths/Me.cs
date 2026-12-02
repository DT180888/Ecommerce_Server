using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ECommerce_API.Common.Security;

namespace ECommerce_API.Modules.Identity.Features.Auths
{
    public static class Me
    {
        public sealed record Response(string Id, string? Email, IList<string> Roles, IList<string> Permissions);

        public sealed record Query : IRequest<Response?>;

        internal sealed class Handler(
            UserManager<IdentityUser> users,
            RoleManager<IdentityRole> roleManager,
            IUserContext userContext
        ) : IRequestHandler<Query, Response?>
        {
            public async Task<Response?> Handle(Query request, CancellationToken ct)
            {
                var userId = userContext.UserId;
                if (string.IsNullOrEmpty(userId))
                {
                    return null;
                }

                var user = await users.FindByIdAsync(userId);
                if (user is null)
                {
                    return null;
                }

                var roles = await users.GetRolesAsync(user);
                
                var claims = await users.GetAllUserClaimsAsync(user, roleManager);
                var permissions = claims
                    .Where(c => c.Type == Permissions.ClaimType)
                    .Select(c => c.Value)
                    .ToList();

                return new Response(user.Id, user.Email, roles, permissions);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/auth/me", async (
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var res = await mediator.Send(new Query(), ct);
                    if (res is null)
                    {
                        return Results.Unauthorized();
                    }
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetMe")
                .WithTags("Auth")
                .RequireAuthorization();
            }
        }
    }
}
